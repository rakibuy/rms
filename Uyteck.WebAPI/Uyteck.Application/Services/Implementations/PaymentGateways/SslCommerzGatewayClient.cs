using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Uyteck.Application.Services.Implementations.PaymentGateways;

/// <summary>
/// SSLCommerz — most widely used BD payment gateway aggregator (cards, mobile banking, net banking).
/// Docs: https://developer.sslcommerz.com/doc/v4/
///
/// NOTE: this is a distinct integration from the existing "SslWireless" SMS provider already in this
/// codebase (Uyteck.Application/Services/Implementations/SslWirelessSmsService.cs) — different company,
/// different product. Config section is named "SslCommerzGateway" to avoid any collision.
///
/// Flow (matches SSLCommerz's documented sequence exactly):
///   1. POST (form-encoded) to /gwprocess/v4/api.php with store_id/store_passwd + order/customer/amount
///      fields → JSON response containing GatewayPageURL (redirect the customer here)
///   2. Customer pays on SSLCommerz's hosted page, gets redirected to success/fail/cancel URLs we supply
///   3. SSLCommerz also POSTs an IPN (Instant Payment Notification) to our webhook URL — either way, we
///      must call the "Order Validation API" (/validator/api/validationserverAPI.php) with val_id to
///      confirm the transaction actually succeeded before trusting it (never trust the redirect alone)
///
/// Setup:
///   1. Register at https://developer.sslcommerz.com (free sandbox store, no real money)
///   2. Get Store ID + Store Password from the sandbox merchant panel
///   3. Add to appsettings.json under "SslCommerzGateway": { "StoreId", "StorePassword", "IsSandbox" }
/// </summary>
public class SslCommerzGatewayClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    private string StoreId       => _config["SslCommerzGateway:StoreId"]       ?? string.Empty;
    private string StorePassword => _config["SslCommerzGateway:StorePassword"] ?? string.Empty;
    private bool   IsSandbox     => !bool.TryParse(_config["SslCommerzGateway:IsSandbox"], out var v) || v;

    private string BaseUrl => IsSandbox
        ? "https://sandbox.sslcommerz.com"
        : "https://securepay.sslcommerz.com";

    public SslCommerzGatewayClient(HttpClient http, IConfiguration config, ILogger logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(StoreId)       && StoreId       != "YOUR_SSLCOMMERZ_STORE_ID" &&
        !string.IsNullOrWhiteSpace(StorePassword) && StorePassword != "YOUR_SSLCOMMERZ_STORE_PASSWORD";

    /// <summary>Step 1: init-session. tranId is our own unique reference (we use the PaymentTransaction
    /// row's id/guid) that SSLCommerz echoes back in the IPN/validation call so we can correlate it.</summary>
    public async Task<(string? GatewayPageUrl, string? SessionKey, string? RawResponse)> InitSessionAsync(
        decimal amount, string tranId, string successUrl, string failUrl, string cancelUrl, string ipnUrl,
        string customerName, string customerEmail, string customerPhone, string customerAddress)
    {
        if (!IsConfigured())
        {
            return (null, null, "SSLCommerz is not configured. Add SslCommerzGateway:StoreId/StorePassword to appsettings.");
        }

        var url = $"{BaseUrl}/gwprocess/v4/api.php";

        var form = new Dictionary<string, string>
        {
            ["store_id"]      = StoreId,
            ["store_passwd"]  = StorePassword,
            ["total_amount"]  = amount.ToString("0.00"),
            ["currency"]      = "BDT",
            ["tran_id"]       = tranId,
            ["success_url"]   = successUrl,
            ["fail_url"]      = failUrl,
            ["cancel_url"]    = cancelUrl,
            ["ipn_url"]       = ipnUrl,
            ["cus_name"]      = customerName,
            ["cus_email"]     = customerEmail,
            ["cus_phone"]     = customerPhone,
            ["cus_add1"]      = customerAddress,
            ["cus_city"]      = "Dhaka",
            ["cus_country"]   = "Bangladesh",
            ["shipping_method"] = "NO",
            ["product_name"]  = "Restaurant Order",
            ["product_category"] = "Food",
            ["product_profile"] = "general"
        };

        try
        {
            var response = await _http.PostAsync(url, new FormUrlEncodedContent(form));
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("SSLCommerz init-session failed: {Status} — {Body}", response.StatusCode, json);
                return (null, null, json);
            }

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var st) ? st.GetString() : null;

            if (!string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            {
                var failedReason = root.TryGetProperty("failedreason", out var fr) ? fr.GetString() : "Unknown reason";
                _logger.LogWarning("SSLCommerz init-session returned status={Status}: {Reason}", status, failedReason);
                return (null, null, json);
            }

            var gatewayPageUrl = root.TryGetProperty("GatewayPageURL", out var gpu) ? gpu.GetString() : null;
            var sessionKey     = root.TryGetProperty("sessionkey", out var sk) ? sk.GetString() : null;

            return (gatewayPageUrl, sessionKey, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSLCommerz init-session exception");
            return (null, null, ex.Message);
        }
    }

    /// <summary>Order Validation API — MUST be called server-to-server before trusting any success
    /// redirect or IPN payload, per SSLCommerz's integration guidelines (never trust the browser redirect
    /// alone, since it can be spoofed by the client).</summary>
    public async Task<(bool IsValid, decimal Amount, string? BankTranId, string? RawResponse)> ValidateTransactionAsync(string valId)
    {
        if (!IsConfigured()) return (false, 0, null, "SSLCommerz is not configured");

        var url = $"{BaseUrl}/validator/api/validationserverAPI.php" +
                  $"?val_id={Uri.EscapeDataString(valId)}" +
                  $"&store_id={Uri.EscapeDataString(StoreId)}" +
                  $"&store_passwd={Uri.EscapeDataString(StorePassword)}" +
                  $"&format=json";

        try
        {
            var response = await _http.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var st) ? st.GetString() : null;
            var amount = root.TryGetProperty("amount", out var amt) && decimal.TryParse(amt.GetString(), out var a) ? a : 0m;
            var bankTranId = root.TryGetProperty("bank_tran_id", out var bti) ? bti.GetString() : null;

            var valid = response.IsSuccessStatusCode &&
                        (string.Equals(status, "VALID", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(status, "VALIDATED", StringComparison.OrdinalIgnoreCase));

            return (valid, amount, bankTranId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSLCommerz validation exception");
            return (false, 0, null, ex.Message);
        }
    }
}
