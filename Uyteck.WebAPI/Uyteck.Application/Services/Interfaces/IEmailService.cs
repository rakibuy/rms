namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Reusable email service abstraction.
/// Swap implementation for SendGrid / AWS SES without changing any business logic.
/// </summary>
public interface IEmailService
{
    // ── Auth emails ───────────────────────────────────────────────────────────
    Task SendPasswordResetEmailAsync(string toEmail, string resetToken);
    Task SendEmailConfirmationAsync(string toEmail, string confirmationToken);
    Task SendWelcomeEmailAsync(string toEmail, string username);

    // ── Event-triggered emails ────────────────────────────────────────────────

    /// <summary>Sent when an admin creates a new user account (includes temporary password).</summary>
    Task SendAccountCreatedEmailAsync(string toEmail, string username, string temporaryPassword);

    /// <summary>Sent when the user's password is changed (security alert).</summary>
    Task SendPasswordChangedEmailAsync(string toEmail, string username);

    /// <summary>Sent when the user's account is deactivated by an admin.</summary>
    Task SendAccountDeactivatedEmailAsync(string toEmail, string username);

    /// <summary>Sent when the user's account is reactivated by an admin.</summary>
    Task SendAccountActivatedEmailAsync(string toEmail, string username);

    /// <summary>Sent when new roles are assigned to the user.</summary>
    Task SendRolesAssignedEmailAsync(string toEmail, string username, List<string> roleNames);

    /// <summary>
    /// Sends a 6-digit OTP to the user's email so they can change their password
    /// from the profile panel without entering the current password.
    /// </summary>
    Task SendPasswordChangeOtpEmailAsync(string toEmail, string username, string otpCode);

    // ── Generic ───────────────────────────────────────────────────────────────
    Task SendGenericEmailAsync(string toEmail, string subject, string htmlBody);
}
