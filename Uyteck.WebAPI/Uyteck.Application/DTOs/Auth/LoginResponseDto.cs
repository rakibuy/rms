namespace Uyteck.Application.DTOs.Auth;

public class LoginResponseDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }
    public string? CountryCode { get; set; }
    public string? LanguageCode { get; set; }
    public List<string> Roles { get; set; } = new();

    /// <summary>
    /// Flat list of all permissions (for JWT token)
    /// Example: ["CREATE", "READ", "UPDATE"]
    /// </summary>
    public List<string> Permissions { get; set; } = new();

    /// <summary>
    /// Structured permissions organized by menu/page
    /// Frontend can determine which actions are allowed on which pages
    /// </summary>
    public List<MenuPermissionDto> MenuPermissions { get; set; } = new();

    // ── Step 11: 2FA ──────────────────────────────────────────────────────────
    /// <summary>True when the user has 2FA enabled — frontend should prompt for TOTP code.</summary>
    public bool    RequiresTwoFactor { get; set; }
    /// <summary>Short-lived pending token passed to /auth/2fa/verify-login.</summary>
    public string? TwoFactorToken    { get; set; }

    // ── Step 12: Force password change ───────────────────────────────────────
    /// <summary>When true, redirect the user to the change-password page immediately.</summary>
    public bool MustChangePassword { get; set; }
}
