using Uyteck.Application.DTOs.EmailTemplate;

namespace Uyteck.Application.Services.Interfaces;

public interface IEmailTemplateService
{
    Task<List<EmailTemplateDto>>  GetAllAsync();
    Task<EmailTemplateDto?>       GetAsync(string name);
    Task<string>                  RenderBodyAsync(string name, Dictionary<string, string> variables);
    Task<string>                  RenderSubjectAsync(string name, Dictionary<string, string> variables);
    Task                          UpsertAsync(UpsertEmailTemplateDto dto, int updatedBy);
    Task                          ResetToDefaultAsync(string name, int updatedBy);
}
