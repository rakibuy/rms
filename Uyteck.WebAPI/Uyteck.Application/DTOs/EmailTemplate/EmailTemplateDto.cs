namespace Uyteck.Application.DTOs.EmailTemplate;

public class EmailTemplateDto
{
    public string Name        { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Subject     { get; set; } = string.Empty;
    public string Body        { get; set; } = string.Empty;
    public bool   IsCustomized { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class UpsertEmailTemplateDto
{
    public string Name    { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body    { get; set; } = string.Empty;
}

public class SendTestEmailDto
{
    public string TemplateName { get; set; } = string.Empty;
    public string ToEmail      { get; set; } = string.Empty;
}
