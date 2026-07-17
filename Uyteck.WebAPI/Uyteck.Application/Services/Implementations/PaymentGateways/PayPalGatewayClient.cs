using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations.PaymentGateways;

/// <summary>
/// PayPal Orders v2 API — hand-rolled REST (Client Credentials OAuth2 + Orders API) rather than the
/// PayPal Checkout SDK NuGet package, same reasoning as StripeGatewayClient: keep every gateway in this
/// build a plain HttpClient client, no new heavyweight SDK dependency for a credential-less integration.
/// Docs: https://developer.paypal.com/docs/api/orders/v2/
///
/// Flow:
///   1. POST /v1/oauth2/token (Basic auth: ClientId:Secret, grant_type=client_credentials) → access_token
///   2. POST /v2/checkout/orders (Bearer access_token, intent=CAPTURE, purchase_units[].amount)
///      → { id, links: [{rel: "approve", href}] } — redirect the customer to the "approve" link
///   3. Customer approves on PayPal's page, redirected back to our return_url with ?token={orderId}
///   4. POST /v2/checkout/orders/{id}/capture → captures the funds, confirms COMPLETED status
///
/// Setup: https://developer.paypal.com/dashboard/applications/sandbox (sandbox app, free)
///   Add to appsettings.json under "PayPal": { "ClientId", "ClientSecret", "IsSandbox" }
/// </summary>
public class PayPalGatewayClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    private string ClientId     => _config["PayPal:ClientId"]     ?? string.Empty;
    private string ClientSecret => _config["PayPal:ClientSecret"] ?? string.Empty;
    private bool   IsSandbox    => !bool.TryParse(_config["PayPal:IsSandbox"], out var v) || v;

    private string BaseUrl => IsSandbox ? "https://api-m.sandbox.paypal.com" : "https://api-m.paypal.com";

    public PayPalGatewayClient(HttpClient http, IConfiguration config, ILogger logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(ClientId)     && ClientId     != "YOUR_PAYPAL_CLIENT_ID" &&
        !string.IsNullOrWhiteSpace(ClientSecret) && ClientSecret != "YOUR_PAYPAL_CLIENT_SECRET";

    private async Task<string?> GetAccessTokenAsync()
    {
        var url = $"{BaseUrl}/v1/oauth2/token";
        var basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}"));

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" })
        };
        request.Headers.Add("Authorization", $"Basic {basicAuth}");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("PayPal oauth2/token failed: {Status} — {Body}", response.StatusCode, json);
                return null;
            }

            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("access_token", out var el) ? el.GetString() : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal oauth2/token exception");
            return null;
        }
    }

    public async Task<(string? ApproveUrl, string? OrderId, string? RawResponse)> CreateOrderAsync(
        decimal amount, string currency, string returnUrl, string cancelUrl, string orderReference)
    {
        if (!IsConfigured())
        {
            return (null, null, "PayPal is not configured. Add PayPal:ClientId/ClientSecret to appsettings.");
        }

        var token = await GetAccessTokenAsync();
        if (token == null)
        {
            return (null, null, "Failed to obtain PayPal access token (check ClientId/ClientSecret)");
        }

        var url = $"{BaseUrl}/v2/checkout/orders";
        var payload = JsonSerializer.Serialize(new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = orderReference,
                    amount = new { currency_code = currency.ToUpperInvariant(), value = amount.ToString("0.00") }
                }
            },
            application_context = new
            {
                return_url = returnUrl,
                cancel_url = cancelUrl,
                user_action = "PAY_NOW"
            }
        });

        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", $"Bearer {token}");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("PayPal create-order failed: {Status} — {Body}", response.StatusCode, json);
                return (null, null, json);
            }

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var orderId = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;

            string? approveUrl = null;
            if (root.TryGetProperty("links", out var links) && links.ValueKind == JsonValueKind.Array)
            {
                foreach (var link in links.EnumerateArray())
                {
                    if (link.TryGetProperty("rel", out var rel) && rel.GetString() == "approve"
                        && link.TryGetProperty("href", out var href))
                    {
                        approveUrl = href.GetString();
                        break;
                    }
                }
            }

            return (approveUrl, orderId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal create-order exception");
            return (null, null, ex.Message);
        }
    }

    public async Task<(bool IsCompleted, string? CaptureId, string? RawResponse)> CaptureOrderAsync(string paypalOrderId)
    {
        if (!IsConfigured()) return (false, null, "PayPal is not configured");

        var token = await GetAccessTokenAsync();
        if (token == null) return (false, null, "Failed to obtain PayPal access token");

        var url = $"{BaseUrl}/v2/checkout/orders/{Uri.EscapeDataString(paypalOrderId)}/capture";
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Authorization", $"Bearer {token}");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var st) ? st.GetString() : null;

            string? captureId = null;
            if (root.TryGetProperty("purchase_units", out var units) && units.ValueKind == JsonValueKind.Array
                && units.GetArrayLength() > 0)
            {
                var firstUnit = units[0];
                if (firstUnit.TryGetProperty("payments", out var payments)
                    && payments.TryGetProperty("captures", out var captures)
                    && captures.ValueKind == JsonValueKind.Array && captures.GetArrayLength() > 0
                    && captures[0].TryGetProperty("id", out var capId))
                {
                    captureId = capId.GetString();
                }
            }

            var completed = response.IsSuccessStatusCode && string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase);
            return (completed, captureId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal capture-order exception");
            return (false, null, ex.Message);
        }
    }
}
