namespace Uyteck.Application.DTOs.Sms;

public class SendSmsDto
{
    /// <summary>Phone with country code, no +. Bangladesh: 8801XXXXXXXXX</summary>
    public string PhoneNumber { get; set; } = string.Empty;
    public string Message     { get; set; } = string.Empty;
}

public class SendBulkSmsDto
{
    public List<string> PhoneNumbers { get; set; } = new();
    public string Message { get; set; } = string.Empty;
}

public class SmsSendResult
{
    public bool   Success     { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? MessageId  { get; set; }
    public string? Error      { get; set; }
}

public class SmsStatusDto
{
    public string Provider    { get; set; } = "SSL Wireless";
    public bool   IsConfigured { get; set; }
    public string Status      { get; set; } = string.Empty;
}
