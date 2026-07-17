using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.AppSetting;
using Uyteck.Application.DTOs.EmailTemplate;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Manages email templates stored in AppSettings with category "EmailTemplate".
/// Keys:  {TemplateName}:Subject  and  {TemplateName}:Body
/// Falls back to built-in defaults when no DB override exists.
/// Placeholders use {{Variable}} syntax.
/// </summary>
public class EmailTemplateService : IEmailTemplateService
{
    private const string Category = "EmailTemplate";

    private readonly IAppSettingService          _settings;
    private readonly ILogger<EmailTemplateService> _logger;

    // ── Built-in default templates ────────────────────────────────────────────
    private static readonly Dictionary<string, (string DisplayName, string Description, string Subject, string Body)> Defaults = new()
    {
        ["PasswordReset"] = (
            "Password Reset",
            "Sent when user requests a password reset",
            "Reset your password — {{AppName}}",
            """
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Password Reset Request</h2>
                <p style="margin:6px 0 0;opacity:.85;font-size:14px">{{AppName}}</p>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hi <strong>{{Username}}</strong>,</p>
                <p>You requested a password reset. Click the button below to set a new password. This link expires in <strong>1 hour</strong>.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{{ResetUrl}}" style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">Reset Password</a>
                </div>
                <p style="color:#6b7280;font-size:13px">If you did not request this, you can safely ignore this email.</p>
              </div>
            </div>
            """
        ),
        ["EmailConfirmation"] = (
            "Email Confirmation",
            "Sent when user registers to verify their email",
            "Confirm your email — {{AppName}}",
            """
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Confirm your email address</h2>
                <p style="margin:6px 0 0;opacity:.85;font-size:14px">{{AppName}}</p>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hi <strong>{{Username}}</strong>, thank you for registering! Please verify your email to activate your account.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{{ConfirmUrl}}" style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">Confirm Email</a>
                </div>
                <p style="color:#6b7280;font-size:13px">This link expires in 24 hours.</p>
              </div>
            </div>
            """
        ),
        ["Welcome"] = (
            "Welcome",
            "Sent to new users after account creation",
            "Welcome to {{AppName}}!",
            """
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#6366f1;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Welcome to {{AppName}}!</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hi <strong>{{Username}}</strong>, your account has been created successfully.</p>
                <p>You can now log in and explore all features.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{{FrontendUrl}}/auth/login" style="background:#6366f1;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">Login Now</a>
                </div>
              </div>
            </div>
            """
        ),
        ["AccountCreated"] = (
            "Account Created by Admin",
            "Sent when an admin creates a user account with a temporary password",
            "Your account has been created — {{AppName}}",
            """
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Your Account Has Been Created</h2>
                <p style="margin:6px 0 0;opacity:.85;font-size:14px">{{AppName}}</p>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hi <strong>{{Username}}</strong>, an administrator has created an account for you.</p>
                <div style="background:#f3f4f6;border-radius:8px;padding:16px;margin:20px 0">
                  <p style="margin:4px 0"><strong>Username:</strong> {{Username}}</p>
                  <p style="margin:4px 0"><strong>Temporary Password:</strong> <code style="background:#e5e7eb;padding:2px 6px;border-radius:4px">{{TempPassword}}</code></p>
                </div>
                <p>Please log in and change your password immediately.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{{FrontendUrl}}/auth/login" style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">Login Now</a>
                </div>
              </div>
            </div>
            """
        ),
        ["PasswordChanged"] = (
            "Password Changed (Security Alert)",
            "Security notification when user's password changes",
            "[{{AppName}}] Password changed — security alert",
            """
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#dc2626;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Password Changed</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hi <strong>{{Username}}</strong>, your password was changed on <strong>{{CurrentDate}}</strong>.</p>
                <p>If you made this change, you can safely ignore this email.</p>
                <p><strong>If you did NOT make this change</strong>, reset your password immediately.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{{FrontendUrl}}/auth/forgot-password" style="background:#dc2626;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">Reset My Password</a>
                </div>
              </div>
            </div>
            """
        ),
    };

    public EmailTemplateService(IAppSettingService settings, ILogger<EmailTemplateService> logger)
    {
        _settings = settings;
        _logger   = logger;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public async Task<List<EmailTemplateDto>> GetAllAsync()
    {
        var dbSettings = await GetAllDbSettingsAsync();
        var result = new List<EmailTemplateDto>();

        foreach (var (name, def) in Defaults)
        {
            var subjectKey = $"{name}:Subject";
            var bodyKey    = $"{name}:Body";
            var isCustom   = dbSettings.ContainsKey(subjectKey) || dbSettings.ContainsKey(bodyKey);

            result.Add(new EmailTemplateDto
            {
                Name         = name,
                DisplayName  = def.DisplayName,
                Description  = def.Description,
                Subject      = dbSettings.TryGetValue(subjectKey, out var s) ? s.SettingValue! : def.Subject,
                Body         = dbSettings.TryGetValue(bodyKey,    out var b) ? b.SettingValue! : def.Body,
                IsCustomized = isCustom,
                UpdatedAt    = isCustom ? (dbSettings.TryGetValue(bodyKey, out var bv) ? bv.UpdatedAt : null) : null
            });
        }

        return result;
    }

    public async Task<EmailTemplateDto?> GetAsync(string name)
    {
        if (!Defaults.TryGetValue(name, out var def)) return null;

        var dbSettings = await GetAllDbSettingsAsync();
        var subjectKey = $"{name}:Subject";
        var bodyKey    = $"{name}:Body";

        return new EmailTemplateDto
        {
            Name         = name,
            DisplayName  = def.DisplayName,
            Description  = def.Description,
            Subject      = dbSettings.TryGetValue(subjectKey, out var s) ? s.SettingValue! : def.Subject,
            Body         = dbSettings.TryGetValue(bodyKey,    out var b) ? b.SettingValue! : def.Body,
            IsCustomized = dbSettings.ContainsKey(subjectKey) || dbSettings.ContainsKey(bodyKey),
            UpdatedAt    = dbSettings.TryGetValue(bodyKey, out var bv) ? bv.UpdatedAt : null
        };
    }

    public async Task<string> RenderBodyAsync(string name, Dictionary<string, string> variables)
    {
        var template = await GetAsync(name);
        return template == null ? string.Empty : ReplaceVariables(template.Body, variables);
    }

    public async Task<string> RenderSubjectAsync(string name, Dictionary<string, string> variables)
    {
        var template = await GetAsync(name);
        return template == null ? string.Empty : ReplaceVariables(template.Subject, variables);
    }

    public async Task UpsertAsync(UpsertEmailTemplateDto dto, int updatedBy)
    {
        await _settings.UpsertAsync(new UpsertAppSettingDto
        {
            SettingKey   = $"{dto.Name}:Subject",
            SettingValue = dto.Subject,
            Category     = Category,
            Description  = $"Subject for {dto.Name} email template"
        }, updatedBy);

        await _settings.UpsertAsync(new UpsertAppSettingDto
        {
            SettingKey   = $"{dto.Name}:Body",
            SettingValue = dto.Body,
            Category     = Category,
            Description  = $"HTML body for {dto.Name} email template"
        }, updatedBy);
    }

    public async Task ResetToDefaultAsync(string name, int updatedBy)
    {
        if (!Defaults.TryGetValue(name, out var def)) return;

        await UpsertAsync(new UpsertEmailTemplateDto
        {
            Name    = name,
            Subject = def.Subject,
            Body    = def.Body
        }, updatedBy);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<Dictionary<string, AppSettingDto>> GetAllDbSettingsAsync()
    {
        var paged = await _settings.GetPagedAsync(new AppSettingFilterDto
        {
            Category = Category,
            Page     = 1,
            PageSize = 200
        });

        return paged.Items.ToDictionary(x => x.SettingKey, x => x);
    }

    private static string ReplaceVariables(string template, Dictionary<string, string> vars)
    {
        foreach (var (key, value) in vars)
            template = template.Replace($"{{{{{key}}}}}", value);
        return template;
    }
}
