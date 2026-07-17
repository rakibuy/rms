using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.WhatsApp;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// WhatsApp messaging via Green API (free developer plan — 1500 msg/month).
/// Docs: https://green-api.com/en/docs/api/sending/SendMessage/
///
/// Setup:
///   1. Register at green-api.com (no credit card needed)
///   2. Create an instance → get idInstance + apiTokenInstance
///   3. Scan the QR code with your WhatsApp
///   4. Add to appsettings.json under "GreenApi": { "IdInstance": "...", "ApiToken": "..." }
/// </summary>
public class WhatsAppService : IWhatsAppService
{
    private readonly HttpClient         _http;
    private readonly IConfiguration     _config;
    private readonly ILogger<WhatsAppService> _logger;

    private string IdInstance  => _config["GreenApi:IdInstance"]  ?? string.Empty;
    private string ApiToken    => _config["GreenApi:ApiToken"]    ?? string.Empty;
    private string BaseUrl     => $"https://api.green-api.com/waInstance{IdInstance}";

    public WhatsAppService(IHttpClientFactory factory, IConfiguration config, ILogger<WhatsAppService> logger)
    {
        _http   = factory.CreateClient("WhatsAppClient");
        _config = config;
        _logger = logger;
    }

    // ── Send single message ───────────────────────────────────────────────────

    public async Task<WhatsAppSendResult> SendMessageAsync(string phoneNumber, string message)
    {
        if (!IsConfigured())
            return Fail(phoneNumber, "Green API is not configured. Add GreenApi:IdInstance and GreenApi:ApiToken to appsettings.");

        var chatId = NormalizePhone(phoneNumber);
        var url    = $"{BaseUrl}/sendMessage/{ApiToken}";

        var body = JsonSerializer.Serialize(new { chatId, message });
        var content = new StringContent(body, Encoding.UTF8, "application/json");

        try
        {
            var response = await _http.PostAsync(url, content);
            var json     = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("WhatsApp send failed for {Phone}: {Status} — {Body}", phoneNumber, response.StatusCode, json);
                return Fail(phoneNumber, $"HTTP {(int)response.StatusCode}: {json}");
            }

            using var doc   = JsonDocument.Parse(json);
            var msgId = doc.RootElement.TryGetProperty("idMessage", out var idEl) ? idEl.GetString() : null;

            _logger.LogInformation("WhatsApp sent to {Phone}, messageId={MsgId}", phoneNumber, msgId);
            return new WhatsAppSendResult { Success = true, PhoneNumber = phoneNumber, MessageId = msgId };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WhatsApp exception sending to {Phone}", phoneNumber);
            return Fail(phoneNumber, ex.Message);
        }
    }

    // ── Send bulk messages ────────────────────────────────────────────────────

    public async Task<List<WhatsAppSendResult>> SendBulkAsync(List<string> phoneNumbers, string message)
    {
        var results = new List<WhatsAppSendResult>();
        foreach (var phone in phoneNumbers)
        {
            var result = await SendMessageAsync(phone, message);
            results.Add(result);

            // Green API free plan recommends 1–2 second gap between sends
            if (phoneNumbers.Count > 1)
                await Task.Delay(1500);
        }
        return results;
    }

    // ── Get instance status ───────────────────────────────────────────────────

    public async Task<WhatsAppStatusDto> GetInstanceStatusAsync()
    {
        if (!IsConfigured())
            return new WhatsAppStatusDto { StateInstance = "notConfigured" };

        var url = $"{BaseUrl}/getStateInstance/{ApiToken}";
        try
        {
            var response = await _http.GetAsync(url);
            var json     = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var state = doc.RootElement.TryGetProperty("stateInstance", out var el)
                ? el.GetString() ?? "unknown"
                : "unknown";

            return new WhatsAppStatusDto { StateInstance = state };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get WhatsApp instance state");
            return new WhatsAppStatusDto { StateInstance = "error" };
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Convert phone number to Green API chatId format: 8801712345678@c.us</summary>
    private static string NormalizePhone(string phone)
    {
        // Strip everything except digits
        var digits = new string(phone.Where(char.IsDigit).ToArray());

        // Remove leading + if present (already stripped above, but just in case)
        digits = digits.TrimStart('0');

        return $"{digits}@c.us";
    }

    private bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(IdInstance) &&
        !string.IsNullOrWhiteSpace(ApiToken)   &&
        IdInstance != "YOUR_INSTANCE_ID"        &&
        ApiToken   != "YOUR_API_TOKEN";

    private static WhatsAppSendResult Fail(string phone, string error) =>
        new() { Success = false, PhoneNumber = phone, Error = error };
}
