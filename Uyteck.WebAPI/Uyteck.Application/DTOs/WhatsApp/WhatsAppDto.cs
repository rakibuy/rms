namespace Uyteck.Application.DTOs.WhatsApp;

// ── Outbound request DTOs ─────────────────────────────────────────────────────

public class SendWhatsAppDto
{
    /// <summary>Phone number with country code — no +, no spaces. Example: 8801712345678</summary>
    public string PhoneNumber { get; set; } = string.Empty;
    public string Message     { get; set; } = string.Empty;
}

public class SendBulkWhatsAppDto
{
    /// <summary>List of phone numbers with country code.</summary>
    public List<string> PhoneNumbers { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}

// ── Response DTOs ────────────────────────────────────────────────────────────

public class WhatsAppSendResult
{
    public bool   Success     { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? MessageId  { get; set; }
    public string? Error      { get; set; }
}

public class WhatsAppStatusDto
{
    /// <summary>authorized | notAuthorized | yellowCard | blocked</summary>
    public string StateInstance { get; set; } = string.Empty;
    public bool   IsConnected   => StateInstance == "authorized";
}
