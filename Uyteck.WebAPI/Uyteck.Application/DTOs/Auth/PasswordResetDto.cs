namespace Uyteck.Application.DTOs.Auth;

/// <summary>POST /auth/refresh-token — client sends only the refresh token in the body.</summary>
public class RefreshTokenRequestDto
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordDto
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordDto
{
    public string Token       { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword     { get; set; } = string.Empty;
}

public class ConfirmEmailDto
{
    public string Token { get; set; } = string.Empty;
}

public class ResendConfirmationDto
{
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// Used by POST /auth/change-password-otp — verifies a 6-digit OTP (sent to the user's
/// registered email) and sets a new password. Works while the user is logged in.
/// </summary>
public class ChangePasswordByOtpDto
{
    public string OtpCode     { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
