using Uyteck.Application.DTOs.WhatsApp;

namespace Uyteck.Application.Services.Interfaces;

public interface IWhatsAppService
{
    Task<WhatsAppSendResult>        SendMessageAsync(string phoneNumber, string message);
    Task<List<WhatsAppSendResult>>  SendBulkAsync(List<string> phoneNumbers, string message);
    Task<WhatsAppStatusDto>         GetInstanceStatusAsync();
}
