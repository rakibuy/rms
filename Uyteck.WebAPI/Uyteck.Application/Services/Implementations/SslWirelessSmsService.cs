using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Sms;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// SMS via SSL Wireless — most popular BD SMS provider.
/// Docs: https://sslwireless.com/sms-api/
///
/// Setup:
///   1. Register at sslwireless.com → get api_token + sid (Sender ID)
///   2. Add to appsettings.json under "SslWireless": { "ApiToken": "...", "SenderID": "COMPANY" }
///
/// Free test: SSL Wireless provides a sandbox/test account on registration.
/// Pricing: ~0.25–0.30 BDT per SMS (masking)
/// </summary>
public class SslWirelessSmsService : ISmsService
{
    private readonly HttpClient  _http;
    private readonly IConfiguration _config;
    private readonly ILogger<SslWirelessSmsService> _logger;

    private string ApiToken  => _config["SslWireless:ApiToken"]  ?? string.Empty;
    private string SenderId  => _config["SslWireless:SenderID"]  ?? string.Empty;
    private const  string ApiUrl = "https://sms.sslwireless.com/pushapi/dynamic/server.php";

    public SslWirelessSmsService(IHttpClientFactory factory, IConfiguration config, ILogger<SslWirelessSmsService> logger)
    {
        _http   = factory.CreateClient("SmsClient");
        _config = config;
        _logger = logger;
    }

    public async Task<SmsSendResult> SendAsync(string phoneNumber, string message)
    {
        if (!IsConfigured())
            return Fail(phoneNumber, "SSL Wireless is not configured. Add SslWireless:ApiToken and SslWireless:SenderID to appsettings.");

        var msisdn  = NormalizePhone(phoneNumber);
        var csmsid  = $"MSG{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid():N[..6]}";

        var url = $"{ApiUrl}?api_token={Uri.EscapeDataString(ApiToken)}" +
                  $"&sid={Uri.EscapeDataString(SenderId)}" +
                  $"&msisdn={Uri.EscapeDataString(msisdn)}" +
                  $"&sms={Uri.EscapeDataString(message)}" +
                  $"&csmsid={Uri.EscapeDataString(csmsid)}";
        try
        {
            var response = await _http.GetAsync(url);
            var json     = await response.Content.ReadAsStringAsync();

            _logger.LogDebug("SSL Wireless response for {Phone}: {Response}", phoneNumber, json);

            using var doc = JsonDocument.Parse(json);
            var root      = doc.RootElement;

            // SSL Wireless returns: { "status": "SUCCESS", "statuscode": "S001", "csmsid": "..." }
            var status    = root.TryGetProperty("status",     out var el1) ? el1.GetString() : null;
            var msgId     = root.TryGetProperty("csmsid",     out var el2) ? el2.GetString() : null;
            var errMsg    = root.TryGetProperty("errormessage", out var el3) ? el3.GetString() : null;

            if (status == "SUCCESS")
            {
                _logger.LogInformation("SMS sent to {Phone}, csmsid={MsgId}", phoneNumber, msgId);
                return new SmsSendResult { Success = true, PhoneNumber = phoneNumber, MessageId = msgId ?? csmsid };
            }

            _logger.LogWarning("SMS failed for {Phone}: {Error}", phoneNumber, errMsg ?? json);
            return Fail(phoneNumber, errMsg ?? $"Provider error: {json}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS exception sending to {Phone}", phoneNumber);
            return Fail(phoneNumber, ex.Message);
        }
    }

    public async Task<List<SmsSendResult>> SendBulkAsync(List<string> phoneNumbers, string message)
    {
        var results = new List<SmsSendResult>();
        foreach (var phone in phoneNumbers)
        {
            results.Add(await SendAsync(phone, message));
            if (phoneNumbers.Count > 1)
                await Task.Delay(500); // avoid flooding the API
        }
        return results;
    }

    public Task<SmsStatusDto> GetStatusAsync() =>
        Task.FromResult(new SmsStatusDto
        {
            Provider     = "SSL Wireless",
            IsConfigured = IsConfigured(),
            Status       = IsConfigured() ? "Configured — ready to send" : "Not configured (add SslWireless settings in appsettings.json)"
        });

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        // BD numbers: if starts with 0, replace with 880
        if (digits.StartsWith("0") && digits.Length == 11)
            digits = "880" + digits[1..];
        return digits;
    }

    private bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(ApiToken) && ApiToken != "YOUR_SSL_WIRELESS_API_TOKEN" &&
        !string.IsNullOrWhiteSpace(SenderId) && SenderId != "YOUR_SENDER_ID";

    private static SmsSendResult Fail(string phone, string error) =>
        new() { Success = false, PhoneNumber = phone, Error = error };
}
