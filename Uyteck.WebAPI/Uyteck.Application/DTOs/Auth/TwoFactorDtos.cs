namespace Uyteck.Application.DTOs.Auth;

/// <summary>Returned by GET /auth/2fa/setup — secret + QR URI to show in the UI.</summary>
public class TwoFactorSetupDto
{
    public string Secret    { get; set; } = string.Empty;
    public string QrCodeUri { get; set; } = string.Empty;
}

/// <summary>POST /auth/2fa/enable — user provides the TOTP code to confirm setup works.</summary>
public class TwoFactorEnableDto
{
    public string Code { get; set; } = string.Empty;
}

/// <summary>POST /auth/2fa/disable — requires current password for security.</summary>
public class TwoFactorDisableDto
{
    public string Password { get; set; } = string.Empty;
}

/// <summary>POST /auth/2fa/verify-login — second step when IsTwoFactorEnabled=true.</summary>
public class TwoFactorVerifyLoginDto
{
    public string TwoFactorToken { get; set; } = string.Empty;
    public string Code           { get; set; } = string.Empty;
    public bool   RememberMe     { get; set; }
}
