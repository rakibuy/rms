using Uyteck.Application.DTOs.Sms;

namespace Uyteck.Application.Services.Interfaces;

public interface ISmsService
{
    Task<SmsSendResult>        SendAsync(string phoneNumber, string message);
    Task<List<SmsSendResult>>  SendBulkAsync(List<string> phoneNumbers, string message);
    Task<SmsStatusDto>         GetStatusAsync();
}
