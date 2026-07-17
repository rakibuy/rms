// ============================================
// EmailService.cs — SMTP-based email service
// ============================================
using System.Net;
using System.Net.Mail;
using Uyteck.Application.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    // Config keys
    private string SmtpHost    => _config["Smtp:Host"]     ?? "smtp.gmail.com";
    private int    SmtpPort    => int.Parse(_config["Smtp:Port"] ?? "587");
    private string SmtpUser    => _config["Smtp:Username"] ?? string.Empty;
    private string SmtpPass    => _config["Smtp:Password"] ?? string.Empty;
    private string FromName    => _config["Smtp:FromName"] ?? "Uyteck";
    private string FrontendUrl => _config["App:FrontendUrl"] ?? "http://localhost:4200";

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetToken)
    {
        var resetUrl = $"{FrontendUrl}/auth/reset-password?token={Uri.EscapeDataString(resetToken)}";

        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Password Reset Request</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>You requested a password reset. Click the button below to set a new password.</p>
                <p>This link expires in <strong>1 hour</strong>.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{resetUrl}"
                     style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Reset Password
                  </a>
                </div>
                <p style="color:#6b7280;font-size:13px">
                  If you did not request this, you can safely ignore this email.
                </p>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, "Reset your password", body);
    }

    public async Task SendEmailConfirmationAsync(string toEmail, string confirmationToken)
    {
        var confirmUrl = $"{FrontendUrl}/auth/confirm-email?token={Uri.EscapeDataString(confirmationToken)}";

        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Confirm your email address</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Thank you for registering! Please verify your email to activate your account.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{confirmUrl}"
                     style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Confirm Email
                  </a>
                </div>
                <p style="color:#6b7280;font-size:13px">This link expires in 24 hours.</p>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, "Confirm your email", body);
    }

    public async Task SendWelcomeEmailAsync(string toEmail, string username)
    {
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto">
              <h2>Welcome, {System.Web.HttpUtility.HtmlEncode(username)}!</h2>
              <p>Your account has been created successfully. You can now log in.</p>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"Welcome to {FromName}!", body);
    }

    // ── Event-triggered emails ────────────────────────────────────────────────

    public async Task SendAccountCreatedEmailAsync(string toEmail, string username, string temporaryPassword)
    {
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Your Account Has Been Created</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hello <strong>{System.Web.HttpUtility.HtmlEncode(username)}</strong>,</p>
                <p>An administrator has created an account for you on <strong>{FromName}</strong>.</p>
                <div style="background:#f3f4f6;border-radius:8px;padding:16px;margin:20px 0">
                  <p style="margin:4px 0"><strong>Username:</strong> {System.Web.HttpUtility.HtmlEncode(username)}</p>
                  <p style="margin:4px 0"><strong>Temporary Password:</strong> <code style="background:#e5e7eb;padding:2px 6px;border-radius:4px">{System.Web.HttpUtility.HtmlEncode(temporaryPassword)}</code></p>
                </div>
                <p>Please log in and change your password immediately.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{FrontendUrl}/auth/login"
                     style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Login Now
                  </a>
                </div>
                <p style="color:#6b7280;font-size:13px">If you did not expect this email, please contact support.</p>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"Your {FromName} account has been created", body);
    }

    public async Task SendPasswordChangedEmailAsync(string toEmail, string username)
    {
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#dc2626;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">⚠️ Password Changed</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hello <strong>{System.Web.HttpUtility.HtmlEncode(username)}</strong>,</p>
                <p>Your password was changed on <strong>{DateTime.UtcNow:MMMM dd, yyyy HH:mm} UTC</strong>.</p>
                <p>If you made this change, you can safely ignore this email.</p>
                <p><strong>If you did NOT make this change</strong>, please contact your administrator immediately or use the password reset link below.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{FrontendUrl}/auth/forgot-password"
                     style="background:#dc2626;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Reset My Password
                  </a>
                </div>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"[{FromName}] Password changed — security alert", body);
    }

    public async Task SendAccountDeactivatedEmailAsync(string toEmail, string username)
    {
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#f59e0b;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Account Deactivated</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hello <strong>{System.Web.HttpUtility.HtmlEncode(username)}</strong>,</p>
                <p>Your account on <strong>{FromName}</strong> has been <strong>deactivated</strong> by an administrator.</p>
                <p>You will not be able to log in until the account is reactivated. Please contact your administrator if you believe this is a mistake.</p>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"[{FromName}] Your account has been deactivated", body);
    }

    public async Task SendAccountActivatedEmailAsync(string toEmail, string username)
    {
        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Account Reactivated</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hello <strong>{System.Web.HttpUtility.HtmlEncode(username)}</strong>,</p>
                <p>Your account on <strong>{FromName}</strong> has been <strong>reactivated</strong>. You can now log in again.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{FrontendUrl}/auth/login"
                     style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Login Now
                  </a>
                </div>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"[{FromName}] Your account has been reactivated", body);
    }

    public async Task SendRolesAssignedEmailAsync(string toEmail, string username, List<string> roleNames)
    {
        var roleList = string.Join(", ", roleNames.Select(r => $"<strong>{System.Web.HttpUtility.HtmlEncode(r)}</strong>"));

        var body = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
              <div style="background:#0f766e;padding:24px;color:white;text-align:center">
                <h2 style="margin:0">Your Roles Have Been Updated</h2>
              </div>
              <div style="padding:28px;background:#ffffff">
                <p>Hello <strong>{System.Web.HttpUtility.HtmlEncode(username)}</strong>,</p>
                <p>An administrator has updated your roles on <strong>{FromName}</strong>.</p>
                <div style="background:#f3f4f6;border-radius:8px;padding:16px;margin:20px 0">
                  <p style="margin:0"><strong>Your current roles:</strong> {roleList}</p>
                </div>
                <p>Your access permissions may have changed. Please log in to see your updated access.</p>
                <div style="text-align:center;margin:24px 0">
                  <a href="{FrontendUrl}"
                     style="background:#0f766e;color:white;padding:12px 28px;text-decoration:none;border-radius:8px;font-weight:bold">
                    Go to Dashboard
                  </a>
                </div>
              </div>
            </div>
            """;

        await SendGenericEmailAsync(toEmail, $"[{FromName}] Your roles have been updated", body);
    }

    public async Task SendPasswordChangeOtpEmailAsync(string toEmail, string username, string otpCode)
    {
        var body = $@"
        <div style='font-family:Inter,Arial,sans-serif;max-width:480px;margin:0 auto;background:#f8fafc;padding:2rem;border-radius:12px;'>
          <div style='text-align:center;margin-bottom:1.5rem;'>
            <div style='display:inline-flex;align-items:center;justify-content:center;width:56px;height:56px;border-radius:14px;background:linear-gradient(135deg,#6366f1,#4f46e5);margin-bottom:.75rem;'>
              <span style='font-size:1.6rem;'>🔑</span>
            </div>
            <h2 style='margin:0;font-size:1.25rem;font-weight:700;color:#1e293b;'>Password Change OTP</h2>
          </div>
          <div style='background:#fff;border-radius:10px;padding:1.5rem;border:1px solid #e2e8f0;'>
            <p style='margin:0 0 1rem;color:#475569;font-size:.9375rem;'>
              Hi <strong>{username}</strong>,
            </p>
            <p style='margin:0 0 1.25rem;color:#475569;font-size:.9375rem;'>
              You requested to change your password. Use the code below in the app.
              This code expires in <strong>10 minutes</strong>.
            </p>
            <!-- OTP Block -->
            <div style='text-align:center;margin:1.5rem 0;'>
              <div style='display:inline-block;background:#f1f5f9;border:2px dashed #6366f1;border-radius:12px;padding:.75rem 2rem;'>
                <span style='font-size:2rem;font-weight:800;letter-spacing:.35em;color:#4f46e5;font-family:monospace;'>{otpCode}</span>
              </div>
            </div>
            <p style='margin:.75rem 0 0;font-size:.8125rem;color:#94a3b8;text-align:center;'>
              If you did not request this, please ignore this email and your password will remain unchanged.
            </p>
          </div>
          <p style='text-align:center;margin-top:1.25rem;font-size:.75rem;color:#94a3b8;'>
            {FromName} &mdash; Security Notification
          </p>
        </div>";

        await SendGenericEmailAsync(toEmail, $"[{FromName}] Your password change OTP", body);
    }

    // ─────────────────────────────────────────────────────────────────────────

    public async Task SendGenericEmailAsync(string toEmail, string subject, string htmlBody)
    {
        if (string.IsNullOrWhiteSpace(SmtpUser) || string.IsNullOrWhiteSpace(SmtpPass))
        {
            _logger.LogWarning("SMTP credentials not configured. Email to {Email} not sent.", toEmail);
            return;
        }

        try
        {
            using var client = new SmtpClient(SmtpHost)
            {
                Port        = SmtpPort,
                Credentials = new NetworkCredential(SmtpUser, SmtpPass),
                EnableSsl   = true
            };

            var mail = new MailMessage
            {
                From       = new MailAddress(SmtpUser, FromName),
                Subject    = subject,
                IsBodyHtml = true,
                Body       = htmlBody
            };
            mail.To.Add(new MailAddress(toEmail));

            await client.SendMailAsync(mail);
            _logger.LogInformation("Email sent to {Email}: {Subject}", toEmail, subject);
        }
        catch (SmtpException ex)
        {
            _logger.LogError(ex, "SMTP error sending email to {Email}", toEmail);
            throw new InvalidOperationException("Failed to send email. Please try again later.", ex);
        }
    }
}
