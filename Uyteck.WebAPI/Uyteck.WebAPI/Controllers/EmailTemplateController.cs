using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.EmailTemplate;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/email-template")]
[Authorize]
public class EmailTemplateController : ControllerBase
{
    private readonly IEmailTemplateService _templateSvc;
    private readonly IEmailService         _emailSvc;
    private readonly ILogger<EmailTemplateController> _logger;

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    public EmailTemplateController(
        IEmailTemplateService templateSvc,
        IEmailService         emailSvc,
        ILogger<EmailTemplateController> logger)
    {
        _templateSvc = templateSvc;
        _emailSvc    = emailSvc;
        _logger      = logger;
    }

    /// <summary>GET /api/email-template — list all templates with their current values</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<EmailTemplateDto>>>> GetAll()
    {
        var templates = await _templateSvc.GetAllAsync();
        return Ok(new ApiResponse<List<EmailTemplateDto>> { Success = true, Data = templates });
    }

    /// <summary>GET /api/email-template/{name}</summary>
    [HttpGet("{name}")]
    public async Task<ActionResult<ApiResponse<EmailTemplateDto>>> GetByName(string name)
    {
        var template = await _templateSvc.GetAsync(name);
        if (template == null)
            return NotFound(new ApiResponse<EmailTemplateDto> { Success = false, Message = "Template not found." });

        return Ok(new ApiResponse<EmailTemplateDto> { Success = true, Data = template });
    }

    /// <summary>POST /api/email-template — create or update a template</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<bool>>> Upsert([FromBody] UpsertEmailTemplateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Subject) || string.IsNullOrWhiteSpace(dto.Body))
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Name, Subject, and Body are required." });

        await _templateSvc.UpsertAsync(dto, CurrentUserId);
        return Ok(new ApiResponse<bool> { Success = true, Message = "Template saved.", Data = true });
    }

    /// <summary>POST /api/email-template/reset/{name} — reset to built-in default</summary>
    [HttpPost("reset/{name}")]
    public async Task<ActionResult<ApiResponse<EmailTemplateDto>>> Reset(string name)
    {
        await _templateSvc.ResetToDefaultAsync(name, CurrentUserId);
        var updated = await _templateSvc.GetAsync(name);
        return Ok(new ApiResponse<EmailTemplateDto> { Success = true, Message = "Reset to default.", Data = updated });
    }

    /// <summary>POST /api/email-template/send-test — send a test email using the current template</summary>
    [HttpPost("send-test")]
    public async Task<ActionResult<ApiResponse<bool>>> SendTest([FromBody] SendTestEmailDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TemplateName) || string.IsNullOrWhiteSpace(dto.ToEmail))
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "TemplateName and ToEmail are required." });

        var template = await _templateSvc.GetAsync(dto.TemplateName);
        if (template == null)
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Template not found." });

        var vars = new Dictionary<string, string>
        {
            ["AppName"]     = "Enterprise App",
            ["Username"]    = "Test User",
            ["ResetUrl"]    = "https://example.com/auth/reset-password?token=TEST",
            ["ConfirmUrl"]  = "https://example.com/auth/confirm-email?token=TEST",
            ["FrontendUrl"] = "https://example.com",
            ["TempPassword"]= "Temp@1234",
            ["CurrentDate"] = DateTime.UtcNow.ToString("MMMM dd, yyyy HH:mm UTC")
        };

        var body    = await _templateSvc.RenderBodyAsync(dto.TemplateName, vars);
        var subject = await _templateSvc.RenderSubjectAsync(dto.TemplateName, vars);

        try
        {
            await _emailSvc.SendGenericEmailAsync(dto.ToEmail, $"[TEST] {subject}", body);
            return Ok(new ApiResponse<bool> { Success = true, Message = $"Test email sent to {dto.ToEmail}", Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send test email");
            return Ok(new ApiResponse<bool> { Success = false, Message = $"Failed to send: {ex.Message}", Data = false });
        }
    }
}
