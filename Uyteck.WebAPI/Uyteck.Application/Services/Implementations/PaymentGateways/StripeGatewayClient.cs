using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Uyteck.Application.Services.Implementations.PaymentGateways;

/// <summary>
/// Stripe Checkout Sessions — hand-rolled REST calls (form-encoded, per Stripe's own API convention)
/// rather than adding the Stripe.net SDK NuGet package, to stay consistent with every other gateway in
/// this file being a plain HttpClient client and to avoid a new heavy dependency for a credential-less
/// build. Docs: https://stripe.com/docs/api/checkout/sessions/create
///
/// Flow:
///   1. POST /v1/checkout/sessions (Bearer secret key, form-encoded line_items/success_url/cancel_url)
///      → { id, url } — redirect the customer to `url`
///   2. Customer pays on Stripe's hosted page, redirected back to success_url with ?session_id={id}
///   3. GET /v1/checkout/sessions/{id} → payment_status ("paid"/"unpaid") confirms the actual result
///
/// Setup: https://dashboard.stripe.com/test/apikeys (test/sandbox keys, no real card needed)
///   Add to appsettings.json under "Stripe": { "SecretKey", "PublishableKey" }
/// </summary>
public class StripeGatewayClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger _logger;

    private string SecretKey => _config["Stripe:SecretKey"] ?? string.Empty;
    private const string ApiBase = "https://api.stripe.com/v1";

    public StripeGatewayClient(HttpClient http, IConfiguration config, ILogger logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(SecretKey) && SecretKey != "YOUR_STRIPE_SECRET_KEY";

    public async Task<(string? SessionUrl, string? SessionId, string? RawResponse)> CreateCheckoutSessionAsync(
        decimal amount, string currency, string successUrl, string cancelUrl, string orderReference)
    {
        if (!IsConfigured())
        {
            return (null, null, "Stripe is not configured. Add Stripe:SecretKey to appsettings.");
        }

        var url = $"{ApiBase}/checkout/sessions";

        // Stripe amounts are in the smallest currency unit (e.g. cents / poisha).
        var unitAmount = (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);

        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["success_url"] = successUrl + "?session_id={CHECKOUT_SESSION_ID}",
            ["cancel_url"] = cancelUrl,
            ["client_reference_id"] = orderReference,
            ["line_items[0][price_data][currency]"] = currency.ToLowerInvariant(),
            ["line_items[0][price_data][product_data][name]"] = $"Order {orderReference}",
            ["line_items[0][price_data][unit_amount]"] = unitAmount.ToString(),
            ["line_items[0][quantity]"] = "1"
        };

        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
        request.Headers.Add("Authorization", $"Bearer {SecretKey}");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Stripe create-session failed: {Status} — {Body}", response.StatusCode, json);
                return (null, null, json);
            }

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var sessionUrl = root.TryGetProperty("url", out var u) ? u.GetString() : null;
            var sessionId = root.TryGetProperty("id", out var i) ? i.GetString() : null;

            return (sessionUrl, sessionId, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stripe create-session exception");
            return (null, null, ex.Message);
        }
    }

    public async Task<(bool IsPaid, string? PaymentIntentId, string? RawResponse)> GetSessionStatusAsync(string sessionId)
    {
        if (!IsConfigured()) return (false, null, "Stripe is not configured");

        var url = $"{ApiBase}/checkout/sessions/{Uri.EscapeDataString(sessionId)}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Authorization", $"Bearer {SecretKey}");

        try
        {
            var response = await _http.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var paymentStatus = root.TryGetProperty("payment_status", out var ps) ? ps.GetString() : null;
            var paymentIntent = root.TryGetProperty("payment_intent", out var pi) ? pi.GetString() : null;

            var isPaid = response.IsSuccessStatusCode && string.Equals(paymentStatus, "paid", StringComparison.OrdinalIgnoreCase);
            return (isPaid, paymentIntent, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stripe get-session exception");
            return (false, null, ex.Message);
        }
    }
}
