using Uyteck.Application.DTOs.Auth;

namespace Uyteck.Application.Services.Interfaces;

public interface IAuthService
{
    // ── Core Auth ──────────────────────────────────────────────────────────
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string ipAddress, string userAgent);
    Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<bool> LogoutAsync(int userId);
    Task<bool> ValidateTokenAsync(string token);
    Task<LoginResponseDto> RefreshTokenAsync(string refreshToken);
    Task<LoginResponseDto> GoogleLoginAsync(string credential, string ipAddress, string userAgent);

    // ── Password Reset ─────────────────────────────────────────────────────
    Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto);
    Task<bool> ResetPasswordAsync(ResetPasswordDto dto);
    Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto);
    Task<bool> SendPasswordChangeOtpAsync(int userId);
    Task<bool> ChangePasswordByOtpAsync(int userId, ChangePasswordByOtpDto dto);

    // ── Email Confirmation ─────────────────────────────────────────────────
    Task<bool> ConfirmEmailAsync(ConfirmEmailDto dto);
    Task<bool> ResendEmailConfirmationAsync(ResendConfirmationDto dto);

    // ── Step 11: Two-Factor Authentication (TOTP) ─────────────────────────
    /// <summary>Generates a new TOTP secret and QR-code URI. User must call Enable2FAAsync to confirm.</summary>
    Task<TwoFactorSetupDto> Generate2FASetupAsync(int userId);
    /// <summary>Verifies the setup code and persists IsTwoFactorEnabled=true.</summary>
    Task<bool> Enable2FAAsync(int userId, string code);
    /// <summary>Disables 2FA after verifying the user's current password.</summary>
    Task<bool> Disable2FAAsync(int userId, string password);
    /// <summary>Second-step login: verifies the pending 2FA token + TOTP code, returns full JWT.</summary>
    Task<LoginResponseDto> Verify2FALoginAsync(TwoFactorVerifyLoginDto dto, string ipAddress, string userAgent);
}
