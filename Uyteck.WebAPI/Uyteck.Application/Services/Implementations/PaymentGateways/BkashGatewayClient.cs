using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations.PaymentGateways;

/// <summary>
/// bKash Tokenized Checkout (PGW) — Bangladesh's largest mobile financial service.
/// Docs: https://developer.bka.sh/docs/tokenized-checkout-url-2 (sandbox base url below)
///
/// Flow (matches bKash's documented Checkout URL sequence exactly):
///   1. POST /tokenized/checkout/token/grant   (app_key/app_secret + username/password) → id_token
///   2. POST /tokenized/checkout/create        (Authorization: id_token, X-App-Key) → bkashURL (redirect) + paymentID
///   3. Customer completes payment on bKash's own page, gets redirected back to our callback URL
///   4. POST /tokenized/checkout/execute       (paymentID) → confirms the payment, returns trxID
///   5. (optional) POST /tokenized/checkout/payment/status — used here for VerifyPaymentAsync/idempotent re-check
///
/// Setup:
///   1. Register at https://developer.bka.sh (sandbox is free, no real money)
///   2. Get AppKey/AppSecret + a sandbox merchant Username/Password
///   3. Add to appsettings.json under "Bkash": { "BaseUrl", "AppKey", "AppSecret", "Username", "Password" }
/// </summary>
public class BkashGatewayClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    private string BaseUrl      => _config["Bkash:BaseUrl"]  ?? "https://tokenized.sandbox.bka.sh/v1.2.0-beta";
    private string AppKey       => _config["Bkash:AppKey"]    ?? string.Empty;
    private string AppSecret    => _config["Bkash:AppSecret"] ?? string.Empty;
    private string Username     => _config["Bkash:Username"]  ?? string.Empty;
    private string Password     => _config["Bkash:Password"]  ?? string.Empty;

    public BkashGatewayClient(HttpClient http, IConfiguration config, ILogger logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(AppKey)    && AppKey    != "YOUR_BKASH_APP_KEY" &&
        !string.IsNullOrWhiteSpace(AppSecret) && AppSecret != "YOUR_BKASH_APP_SECRET" &&
        !string.IsNullOrWhiteSpace(Username)  && Username  != "YOUR_BKASH_SANDBOX_USERNAME" &&
        !string.IsNullOrWhiteSpace(Password)  && Password  != "YOUR_BKASH_SANDBOX_PASSWORD";

    /// <summary>Step 1: grant-token. Returns null on failure (never throws — caller decides how to react).</summary>
    private async Task<string?> GrantTokenAsync()
    {
        var url = $"{BaseUrl}/tokenized/checkout/token/grant";
        var payload = JsonSerializer.Serialize(new
        {
            app_key = AppKey,
            app_secret = AppSecret
        });

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("username", Username);
        request.Headers.Add("password", Password);
        request.Headers.Add("Accept", "application/json");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("bKash grant-token failed: {Status} — {Body}", response.StatusCode, json);
                return null;
            }

            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("id_token", out var el) ? el.GetString() : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "bKash grant-token exception");
            return null;
        }
    }

    /// <summary>Step 2: create-payment. amount is formatted "0.00" per bKash's documented requirement
    /// (string, not a number). Returns (bkashURL, paymentID) or (null, null) on failure.</summary>
    public async Task<(string? RedirectUrl, string? PaymentId, string? RawResponse)> CreatePaymentAsync(
        decimal amount, string merchantInvoiceNumber, string callbackUrl)
    {
        if (!IsConfigured())
        {
            return (null, null, "bKash is not configured. Add Bkash:AppKey/AppSecret/Username/Password to appsettings.");
        }

        var token = await GrantTokenAsync();
        if (token == null)
        {
            return (null, null, "Failed to obtain bKash id_token (grant-token call failed or credentials invalid)");
        }

        var url = $"{BaseUrl}/tokenized/checkout/create";
        var payload = JsonSerializer.Serialize(new
        {
            mode = "0011", // Checkout (URL) mode per bKash docs
            payerReference = merchantInvoiceNumber,
            callbackURL = callbackUrl,
            amount = amount.ToString("0.00"),
            currency = "BDT",
            intent = "sale",
            merchantInvoiceNumber
        });

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", token);
        request.Headers.Add("X-App-Key", AppKey);
        request.Headers.Add("Accept", "application/json");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("bKash create-payment failed: {Status} — {Body}", response.StatusCode, json);
                return (null, null, json);
            }

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var bkashUrl = root.TryGetProperty("bkashURL", out var urlEl) ? urlEl.GetString() : null;
            var paymentId = root.TryGetProperty("paymentID", out var idEl) ? idEl.GetString() : null;

            return (bkashUrl, paymentId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "bKash create-payment exception");
            return (null, null, ex.Message);
        }
    }

    /// <summary>Step 4: execute-payment — confirms the payment after the customer returns from bKash's
    /// page. Returns (isSuccessful, trxId, rawResponse).</summary>
    public async Task<(bool Success, string? TrxId, string? RawResponse)> ExecutePaymentAsync(string paymentId)
    {
        if (!IsConfigured()) return (false, null, "bKash is not configured");

        var token = await GrantTokenAsync();
        if (token == null) return (false, null, "Failed to obtain bKash id_token");

        var url = $"{BaseUrl}/tokenized/checkout/execute";
        var payload = JsonSerializer.Serialize(new { paymentID = paymentId });

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", token);
        request.Headers.Add("X-App-Key", AppKey);
        request.Headers.Add("Accept", "application/json");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var status = root.TryGetProperty("transactionStatus", out var st) ? st.GetString() : null;
            var trxId = root.TryGetProperty("trxID", out var trx) ? trx.GetString() : null;

            var success = response.IsSuccessStatusCode && string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase);
            return (success, trxId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "bKash execute-payment exception");
            return (false, null, ex.Message);
        }
    }

    /// <summary>Step 5: query-payment-status — used to re-verify idempotently without re-executing.</summary>
    public async Task<(bool IsCompleted, string? TrxId, string? RawResponse)> QueryPaymentStatusAsync(string paymentId)
    {
        if (!IsConfigured()) return (false, null, "bKash is not configured");

        var token = await GrantTokenAsync();
        if (token == null) return (false, null, "Failed to obtain bKash id_token");

        var url = $"{BaseUrl}/tokenized/checkout/payment/status";
        var payload = JsonSerializer.Serialize(new { paymentID = paymentId });

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", token);
        request.Headers.Add("X-App-Key", AppKey);
        request.Headers.Add("Accept", "application/json");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var status = root.TryGetProperty("transactionStatus", out var st) ? st.GetString() : null;
            var trxId = root.TryGetProperty("trxID", out var trx) ? trx.GetString() : null;

            var completed = response.IsSuccessStatusCode && string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase);
            return (completed, trxId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "bKash query-payment-status exception");
            return (false, null, ex.Message);
        }
    }
}
