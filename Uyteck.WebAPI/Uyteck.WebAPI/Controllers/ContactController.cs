// ============================================
// ContactController.cs
// POST /api/contact/send  — forwards contact form to owner email via Gmail SMTP
// ============================================
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly ILogger<ContactController> _logger;

    public ContactController(IConfiguration config, ILogger<ContactController> logger)
    {
        _config = config;
        _logger = logger;
    }

    public record ContactRequest(string Name, string Email, string Subject, string Message);

    /// <summary>
    /// Accepts a contact form submission and forwards it to the site owner via Gmail SMTP.
    /// </summary>
    [HttpPost("send")]
    [EnableRateLimiting("contact")]
    public async Task<IActionResult> SendContact([FromBody] ContactRequest request)
    {
        // ── Basic input validation ──────────────────────────────────────────
        if (request is null
            || string.IsNullOrWhiteSpace(request.Name)
            || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Subject)
            || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new { success = false, message = "All fields are required." });
        }

        // Enforce reasonable size limits (security against large payloads)
        if (request.Name.Length > 100 || request.Email.Length > 255
            || request.Subject.Length > 200 || request.Message.Length > 2000)
        {
            return BadRequest(new { success = false, message = "Input exceeds maximum allowed length." });
        }

        // Validate email format
        if (!IsValidEmail(request.Email))
            return BadRequest(new { success = false, message = "Invalid email address." });

        // ── SMTP configuration ──────────────────────────────────────────────
        var smtpHost      = _config["Smtp:Host"]     ?? "smtp.gmail.com";
        var smtpPort      = int.Parse(_config["Smtp:Port"] ?? "587");
        var smtpUser      = _config["Smtp:Username"] ?? "";
        var smtpPass      = _config["Smtp:Password"] ?? "";
        var ownerEmail    = _config["Smtp:OwnerEmail"] ?? smtpUser;

        if (string.IsNullOrEmpty(smtpUser) || string.IsNullOrEmpty(smtpPass))
        {
            _logger.LogWarning("SMTP credentials are not configured.");
            return StatusCode(503, new { success = false, message = "Email service is temporarily unavailable." });
        }

        try
        {
            using var smtpClient = new SmtpClient(smtpHost)
            {
                Port        = smtpPort,
                Credentials = new NetworkCredential(smtpUser, smtpPass),
                EnableSsl   = true,
            };

            // ── Email to owner ─────────────────────────────────────────────
            var ownerMail = new MailMessage
            {
                From       = new MailAddress(smtpUser, "DailyEnglishTech Contact Form"),
                Subject    = $"[Contact Form] {request.Subject}",
                IsBodyHtml = true,
                Body       = BuildOwnerEmailBody(request),
            };
            ownerMail.To.Add(ownerEmail);
            ownerMail.ReplyToList.Add(new MailAddress(request.Email, request.Name));

            await smtpClient.SendMailAsync(ownerMail);

            // ── Auto-reply to sender ────────────────────────────────────────
            var autoReply = new MailMessage
            {
                From       = new MailAddress(smtpUser, "DailyEnglishTech"),
                Subject    = "We received your message — DailyEnglishTech",
                IsBodyHtml = true,
                Body       = BuildAutoReplyBody(request.Name),
            };
            autoReply.To.Add(new MailAddress(request.Email, request.Name));

            await smtpClient.SendMailAsync(autoReply);

            _logger.LogInformation("Contact form submitted by {Email}, subject: {Subject}", request.Email, request.Subject);

            return Ok(new { success = true, message = "Message sent successfully." });
        }
        catch (SmtpException ex)
        {
            _logger.LogError(ex, "SMTP error sending contact email from {Email}", request.Email);
            return StatusCode(500, new { success = false, message = "Failed to send message. Please try again later." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in contact form");
            return StatusCode(500, new { success = false, message = "An unexpected error occurred." });
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static bool IsValidEmail(string email)
    {
        try
        {
            return Regex.IsMatch(email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
                RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2));
        }
        catch
        {
            return false;
        }
    }

    private static string BuildOwnerEmailBody(ContactRequest req) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
          <div style="background:#0f766e;padding:24px;color:white;text-align:center">
            <h2 style="margin:0;font-size:20px">📬 New Contact Form Submission</h2>
            <p style="margin:6px 0 0;opacity:0.85;font-size:14px">DailyEnglishTech — dailyenglishpractice.tech</p>
          </div>
          <div style="padding:24px;background:#ffffff">
            <table style="width:100%;border-collapse:collapse">
              <tr><td style="padding:10px;font-weight:bold;color:#374151;width:120px">Name:</td><td style="padding:10px;color:#111827">{System.Web.HttpUtility.HtmlEncode(req.Name)}</td></tr>
              <tr style="background:#f9fafb"><td style="padding:10px;font-weight:bold;color:#374151">Email:</td><td style="padding:10px"><a href="mailto:{System.Web.HttpUtility.HtmlEncode(req.Email)}" style="color:#0f766e">{System.Web.HttpUtility.HtmlEncode(req.Email)}</a></td></tr>
              <tr><td style="padding:10px;font-weight:bold;color:#374151">Subject:</td><td style="padding:10px;color:#111827">{System.Web.HttpUtility.HtmlEncode(req.Subject)}</td></tr>
            </table>
            <div style="margin-top:16px;padding:16px;background:#f9fafb;border-radius:8px;border-left:4px solid #0f766e">
              <p style="margin:0 0 8px;font-weight:bold;color:#374151">Message:</p>
              <p style="margin:0;color:#374151;white-space:pre-wrap;font-size:14px;line-height:1.6">{System.Web.HttpUtility.HtmlEncode(req.Message)}</p>
            </div>
            <p style="margin-top:20px;font-size:12px;color:#6b7280">Reply directly to this email to respond to {System.Web.HttpUtility.HtmlEncode(req.Name)}.</p>
          </div>
        </div>
        """;

    private static string BuildAutoReplyBody(string name) => $"""
        <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;border:1px solid #e5e7eb;border-radius:12px;overflow:hidden">
          <div style="background:#0f766e;padding:24px;color:white;text-align:center">
            <h2 style="margin:0;font-size:20px">✅ Message Received!</h2>
            <p style="margin:6px 0 0;opacity:0.85;font-size:14px">DailyEnglishTech — dailyenglishpractice.tech</p>
          </div>
          <div style="padding:24px;background:#ffffff">
            <p style="color:#374151;font-size:15px">Hi <strong>{System.Web.HttpUtility.HtmlEncode(name)}</strong>,</p>
            <p style="color:#374151;font-size:14px;line-height:1.7">Thank you for contacting us! We have received your message and will get back to you within <strong>1–2 business days</strong>.</p>
            <p style="color:#374151;font-size:14px;line-height:1.7">In the meantime, you can browse our <a href="https://dailyenglishpractice.tech/help" style="color:#0f766e">Help Center</a> for quick answers to common questions.</p>
            <p style="color:#6b7280;font-size:13px;margin-top:24px">— The DailyEnglishTech Team 🌟</p>
          </div>
        </div>
        """;
}
