using Uyteck.Application.DTOs.Auth;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger      = logger;
    }

    // ════════════════════════════════════════════════════════════════════════
    // LOGIN / REGISTER / LOGOUT
    // ════════════════════════════════════════════════════════════════════════

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login([FromBody] LoginRequestDto request)
    {
        try
        {
            var ip        = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
            var result    = await _authService.LoginAsync(request, ip, userAgent);

            return Ok(new ApiResponse<LoginResponseDto> { Success = true, Message = "Login successful", Data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<LoginResponseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed");
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "Login failed" });
        }
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Register([FromBody] RegisterRequestDto request)
    {
        try
        {
            var result = await _authService.RegisterAsync(request);
            return Ok(new ApiResponse<LoginResponseDto> { Success = true, Message = "Registration successful", Data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed");
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "Registration failed" });
        }
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> Logout()
    {
        try
        {
            // Step 3 & 15: LogoutAsync now revokes all sessions/refresh tokens by userId
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.LogoutAsync(userId);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Logout successful", Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Logout failed");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Logout failed" });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // REFRESH TOKEN — Step 2: [AllowAnonymous], reads refresh token from body
    // ════════════════════════════════════════════════════════════════════════

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request?.RefreshToken))
                return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "Refresh token is required." });

            var result = await _authService.RefreshTokenAsync(request.RefreshToken);
            return Ok(new ApiResponse<LoginResponseDto> { Success = true, Message = "Token refreshed", Data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<LoginResponseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token refresh failed");
            return Unauthorized(new ApiResponse<LoginResponseDto> { Success = false, Message = "Token refresh failed" });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // GOOGLE OAUTH — Step 7: rate limiting added
    // ════════════════════════════════════════════════════════════════════════

    [HttpPost("google")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Credential))
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "Google credential is required." });

        try
        {
            var ip        = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
            var result    = await _authService.GoogleLoginAsync(request.Credential, ip, userAgent);
            return Ok(new ApiResponse<LoginResponseDto> { Success = true, Message = "Google login successful", Data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<LoginResponseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google login failed");
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "Google login failed" });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // PASSWORD RESET
    // ════════════════════════════════════════════════════════════════════════

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<bool>>> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _authService.ForgotPasswordAsync(dto);
        return Ok(new ApiResponse<bool> { Success = true, Message = "If that email exists, a reset link has been sent.", Data = true });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<bool>>> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        try
        {
            await _authService.ResetPasswordAsync(dto);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Password reset successfully.", Data = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ResetPassword error");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Password reset failed." });
        }
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.ChangePasswordAsync(userId, dto);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Password changed successfully.", Data = true });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ChangePassword error");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Password change failed." });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // PASSWORD CHANGE VIA OTP
    // ════════════════════════════════════════════════════════════════════════

    [HttpPost("send-password-otp")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> SendPasswordOtp()
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.SendPasswordChangeOtpAsync(userId);
            return Ok(new ApiResponse<bool> { Success = true, Message = "OTP sent to your registered email.", Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SendPasswordOtp failed");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
    }

    [HttpPost("change-password-otp")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> ChangePasswordByOtp([FromBody] ChangePasswordByOtpDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.ChangePasswordByOtpAsync(userId, dto);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Password changed successfully.", Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ChangePasswordByOtp failed");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // EMAIL CONFIRMATION
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet("confirm-email")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<bool>>> ConfirmEmail([FromQuery] string token)
    {
        try
        {
            await _authService.ConfirmEmailAsync(new ConfirmEmailDto { Token = token });
            return Ok(new ApiResponse<bool> { Success = true, Message = "Email confirmed successfully.", Data = true });
        }
        catch (Exception ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
    }

    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<bool>>> ResendConfirmation([FromBody] ResendConfirmationDto dto)
    {
        try
        {
            await _authService.ResendEmailConfirmationAsync(dto);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Confirmation email sent.", Data = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ResendConfirmation error");
            return Ok(new ApiResponse<bool> { Success = true, Message = "Confirmation email sent.", Data = true });
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // STEP 11: TWO-FACTOR AUTHENTICATION (TOTP)
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Generates a new TOTP secret and QR code URI. Scan with any authenticator app.</summary>
    [HttpGet("2fa/setup")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<TwoFactorSetupDto>>> TwoFactorSetup()
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            var result = await _authService.Generate2FASetupAsync(userId);
            return Ok(new ApiResponse<TwoFactorSetupDto> { Success = true, Message = "Scan the QR code with your authenticator app.", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2FA setup failed");
            return BadRequest(new ApiResponse<TwoFactorSetupDto> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Confirm the TOTP code works, then enable 2FA permanently.</summary>
    [HttpPost("2fa/enable")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> TwoFactorEnable([FromBody] TwoFactorEnableDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.Enable2FAAsync(userId, dto.Code);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Two-factor authentication enabled.", Data = true });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2FA enable failed");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Disable 2FA (requires current password for security).</summary>
    [HttpPost("2fa/disable")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<bool>>> TwoFactorDisable([FromBody] TwoFactorDisableDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            await _authService.Disable2FAAsync(userId, dto.Password);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Two-factor authentication disabled.", Data = true });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2FA disable failed");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Second step of 2FA login — verify the TOTP code and receive a full JWT.</summary>
    [HttpPost("2fa/verify-login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> TwoFactorVerifyLogin([FromBody] TwoFactorVerifyLoginDto dto)
    {
        try
        {
            var ip        = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();
            var result    = await _authService.Verify2FALoginAsync(dto, ip, userAgent);
            return Ok(new ApiResponse<LoginResponseDto> { Success = true, Message = "Login successful", Data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new ApiResponse<LoginResponseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "2FA verify-login failed");
            return BadRequest(new ApiResponse<LoginResponseDto> { Success = false, Message = "2FA verification failed." });
        }
    }
}

public record GoogleLoginRequest(string Credential);
