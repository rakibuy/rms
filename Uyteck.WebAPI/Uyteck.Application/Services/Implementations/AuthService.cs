using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AutoMapper;
using Uyteck.Application.DTOs.Auth;
using Uyteck.Application.Helpers;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.DTOs;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Uyteck.Application.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthService> _logger;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notificationService;
    private readonly string _jwtSecret;
    private readonly int _jwtExpireMinutes;
    private readonly int _refreshTokenExpireDays;
    private readonly int _rememberMeExpireMinutes;
    private readonly int _rememberMeRefreshExpireDays;
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 15;

    public AuthService(
        IUnitOfWork          unitOfWork,
        IMapper              mapper,
        IConfiguration       config,
        ILogger<AuthService> logger,
        IEmailService        emailService,
        INotificationService notificationService)
    {
        _unitOfWork             = unitOfWork;
        _mapper                 = mapper;
        _config                 = config;
        _emailService           = emailService;
        _notificationService    = notificationService;
        _logger                 = logger;
        _jwtSecret              = _config["Jwt:Secret"] ?? "DevOnly-LocalSecret-NotForProduction-ChangeThisInProd!";
        _jwtExpireMinutes       = int.Parse(_config["Jwt:ExpireMinutes"]               ?? "60");
        _refreshTokenExpireDays = int.Parse(_config["Jwt:RefreshTokenExpireDays"]      ?? "7");
        _rememberMeExpireMinutes     = int.Parse(_config["Jwt:RememberMeExpireMinutes"]     ?? "10080"); // 7 days
        _rememberMeRefreshExpireDays = int.Parse(_config["Jwt:RememberMeRefreshExpireDays"] ?? "30");
    }

    // ════════════════════════════════════════════════════════════════════════
    // LOGIN
    // ════════════════════════════════════════════════════════════════════════

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, string ipAddress, string userAgent)
    {
        try
        {
            _logger.LogInformation("Login attempt for: {UsernameOrEmail}", request.UsernameOrEmail);

            var user = await _unitOfWork.Users.GetByUsernameOrEmailAsync(request.UsernameOrEmail);
            if (user == null)
            {
                _logger.LogWarning("User not found: {UsernameOrEmail}", request.UsernameOrEmail);
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            // ── Step 6: Account lockout check ────────────────────────────────────
            if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.UtcNow)
            {
                var mins = (int)Math.Ceiling((user.LockedUntil.Value - DateTime.UtcNow).TotalMinutes);
                throw new UnauthorizedAccessException($"Account is locked. Try again in {mins} minute(s).");
            }

            // ── Password verification ─────────────────────────────────────────────
            if (!VerifyPassword(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Invalid password for: {UsernameOrEmail}", request.UsernameOrEmail);

                // Step 6: Increment failed attempts, lock after threshold
                user.FailedLoginAttempts++;
                if (user.FailedLoginAttempts >= MaxFailedAttempts)
                {
                    user.LockedUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                    _logger.LogWarning("Account locked for {Username} after {Attempts} failed attempts",
                        user.Username, user.FailedLoginAttempts);
                }
                await _unitOfWork.Users.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync();

                throw new UnauthorizedAccessException("Invalid credentials");
            }

            if (user.IsActive != true)
            {
                _logger.LogWarning("Inactive user attempted login: {UsernameOrEmail}", request.UsernameOrEmail);
                throw new UnauthorizedAccessException("User account is inactive");
            }

            // Step 6: Reset failed attempts on successful password verification
            if (user.FailedLoginAttempts > 0 || user.LockedUntil.HasValue)
            {
                user.FailedLoginAttempts = 0;
                user.LockedUntil         = null;
            }

            // ── Step 11: 2FA check ───────────────────────────────────────────────
            if (user.IsTwoFactorEnabled && !string.IsNullOrEmpty(user.TwoFactorSecret))
            {
                var pendingToken = GenerateSecureToken();
                var twoFaRecord  = new UserVerificationToken
                {
                    UserId    = user.Id,
                    Token     = pendingToken,
                    TokenType = "2FA_LOGIN",
                    ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<UserVerificationToken>().AddAsync(twoFaRecord);

                user.LastLoginAt = DateTime.UtcNow;
                await _unitOfWork.Users.UpdateAsync(user);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("2FA required for user {UserId}", user.Id);

                return new LoginResponseDto
                {
                    UserId           = user.Id,
                    Username         = user.Username,
                    Email            = user.Email,
                    RequiresTwoFactor = true,
                    TwoFactorToken   = pendingToken
                };
            }

            return await CompleteLoginAsync(user, request.RememberMe, ipAddress, userAgent);
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed for {UsernameOrEmail}", request.UsernameOrEmail);
            throw new ApplicationException($"Login failed: {ex.Message}");
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // REGISTER
    // ════════════════════════════════════════════════════════════════════════

    public async Task<LoginResponseDto> RegisterAsync(RegisterRequestDto request)
    {
        var existingUser = await _unitOfWork.Users.GetByUsernameOrEmailAsync(request.Username);
        if (existingUser != null)
            throw new InvalidOperationException("Username or email already exists");

        var user = _mapper.Map<User>(request);
        user.PasswordHash = HashPassword(request.Password);
        user.IsActive     = true;
        user.CreatedAt    = DateTime.UtcNow;

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        var defaultRole = await _unitOfWork.Roles.GetByNameAsync("user")
                       ?? await _unitOfWork.Roles.GetByNameAsync("User");
        if (defaultRole == null)
            throw new InvalidOperationException("Default 'user' role not found. Seed the Roles table.");

        await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
        {
            UserId     = user.Id,
            RoleId     = defaultRole.Id,
            AssignedAt = DateTime.UtcNow,
            CreatedAt  = DateTime.UtcNow,
            IsDeleted  = false
        });
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("New user registered: {Username}, role: {Role}", user.Username, defaultRole.Name);

        return await LoginAsync(new LoginRequestDto
        {
            UsernameOrEmail = request.Username,
            Password        = request.Password
        }, string.Empty, string.Empty);
    }

    // ════════════════════════════════════════════════════════════════════════
    // LOGOUT — Step 3 & 15: revoke all refresh tokens + sessions
    // ════════════════════════════════════════════════════════════════════════

    public async Task<bool> LogoutAsync(int userId)
    {
        await RevokeAllUserSessionsAsync(userId, "Logout");
        _logger.LogInformation("User {UserId} logged out, all sessions revoked", userId);
        return true;
    }

    // ════════════════════════════════════════════════════════════════════════
    // VALIDATE TOKEN
    // ════════════════════════════════════════════════════════════════════════

    public async Task<bool> ValidateTokenAsync(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key          = Encoding.ASCII.GetBytes(_jwtSecret);

            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey         = new SymmetricSecurityKey(key),
                ValidateIssuer           = true,
                ValidIssuer              = _config["Jwt:Issuer"],
                ValidateAudience         = true,
                ValidAudience            = _config["Jwt:Audience"],
                ValidateLifetime         = true,
                ClockSkew                = TimeSpan.Zero
            }, out _);

            return true;
        }
        catch
        {
            return false;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // REFRESH TOKEN — Step 2: accepts the actual refresh token string
    // ════════════════════════════════════════════════════════════════════════

    public async Task<LoginResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var storedTokens = await _unitOfWork.Repository<RefreshToken>()
            .FindAsync(rt => rt.Token == refreshToken);
        var storedToken = storedTokens.FirstOrDefault();

        if (storedToken == null || !storedToken.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await _unitOfWork.Users.GetUserWithRolesAsync(storedToken.UserId);
        if (user == null || user.IsActive != true)
            throw new UnauthorizedAccessException("User not found or inactive.");

        // Rotate: revoke old, issue new
        storedToken.RevokedAt      = DateTime.UtcNow;
        storedToken.RevokeReason   = "Rotation";
        await _unitOfWork.Repository<RefreshToken>().UpdateAsync(storedToken);

        var newRefreshToken = new RefreshToken
        {
            UserId      = user.Id,
            Token       = GenerateSecureToken(),
            ExpiresAt   = DateTime.UtcNow.AddDays(_refreshTokenExpireDays),
            CreatedAt   = DateTime.UtcNow
        };
        storedToken.ReplacedByToken = newRefreshToken.Token;
        await _unitOfWork.Repository<RefreshToken>().AddAsync(newRefreshToken);

        var permissions       = await _unitOfWork.Users.GetUserPermissionsAsync(user.Id);
        var permissionList    = permissions.ToList();
        var menuPermissionsData = await _unitOfWork.Users.GetUserMenuPermissionsAsync(user.Id);
        var menuPermissions   = menuPermissionsData.Select(mp => new MenuPermissionDto
        {
            MenuId      = mp.MenuId,
            MenuTitle   = mp.MenuTitle,
            MenuUrl     = mp.MenuUrl,
            MenuIcon    = mp.MenuIcon,
            Permissions = mp.Permissions
        }).ToList();

        var roles        = user.UserRoleUsers.Select(ur => ur.Role.Name).ToList();
        var newJwtToken  = GenerateJwtToken(user, roles, permissionList, _jwtExpireMinutes);
        var expiresAt    = DateTime.UtcNow.AddMinutes(_jwtExpireMinutes);

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Refresh token rotated for user {UserId}", user.Id);

        return new LoginResponseDto
        {
            UserId                = user.Id,
            Username              = user.Username,
            Email                 = user.Email,
            Token                 = newJwtToken,
            RefreshToken          = newRefreshToken.Token,
            ExpiresAt             = expiresAt,
            RefreshTokenExpiresAt = newRefreshToken.ExpiresAt,
            CountryCode           = user.CountryCode,
            LanguageCode          = user.LanguageCode,
            Roles                 = roles,
            Permissions           = permissionList,
            MenuPermissions       = menuPermissions,
            MustChangePassword    = user.MustChangePassword
        };
    }

    // ════════════════════════════════════════════════════════════════════════
    // GOOGLE OAUTH — Step 1 (compile fix) + Step 4 (roleId fix)
    // ════════════════════════════════════════════════════════════════════════

    public async Task<LoginResponseDto> GoogleLoginAsync(string credential, string ipAddress, string userAgent)
    {
        var googlePayload = await VerifyGoogleTokenAsync(credential);

        var email     = googlePayload.GetValueOrDefault("email")      ?? throw new UnauthorizedAccessException("Google token missing email.");
        var googleId  = googlePayload.GetValueOrDefault("sub")        ?? throw new UnauthorizedAccessException("Google token missing sub.");
        var firstName = googlePayload.GetValueOrDefault("given_name")  ?? "";
        var lastName  = googlePayload.GetValueOrDefault("family_name") ?? "";
        var avatarUrl = googlePayload.GetValueOrDefault("picture")     ?? "";

        var expectedClientId = _config["GoogleOAuth:ClientId"];
        if (!string.IsNullOrEmpty(expectedClientId))
        {
            var aud = googlePayload.GetValueOrDefault("aud") ?? "";
            if (aud != expectedClientId)
                throw new UnauthorizedAccessException("Google token audience mismatch.");
        }

        var user = await _unitOfWork.Users.GetByEmailAsync(email);

        if (user == null)
        {
            var username = await GenerateUniqueUsernameAsync(email);
            user = new User
            {
                Username     = username,
                Email        = email,
                FirstName    = firstName,
                LastName     = lastName,
                GoogleId     = googleId,
                AvatarUrl    = avatarUrl,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
                IsActive     = true,
                CreatedAt    = DateTime.UtcNow,
            };
            await _unitOfWork.Users.AddAsync(user);
            await _unitOfWork.SaveChangesAsync();

            // Step 4: dynamic role lookup instead of hardcoded RoleId = 4
            var defaultRole = await _unitOfWork.Roles.GetByNameAsync("user")
                           ?? await _unitOfWork.Roles.GetByNameAsync("User");
            if (defaultRole == null)
                throw new InvalidOperationException("Default 'user' role not found.");

            await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
            {
                UserId     = user.Id,
                RoleId     = defaultRole.Id,
                AssignedAt = DateTime.UtcNow,
                CreatedAt  = DateTime.UtcNow,
                IsDeleted  = false
            });
            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("New Google OAuth user created: {Email}", email);
        }
        else
        {
            var changed = false;
            if (user.GoogleId == null)                                             { user.GoogleId   = googleId;   changed = true; }
            if (string.IsNullOrEmpty(user.AvatarUrl) && !string.IsNullOrEmpty(avatarUrl)) { user.AvatarUrl = avatarUrl; changed = true; }
            if (changed) { user.UpdatedAt = DateTime.UtcNow; await _unitOfWork.Users.UpdateAsync(user); await _unitOfWork.SaveChangesAsync(); }
        }

        if (user.IsActive != true)
            throw new UnauthorizedAccessException("User account is inactive.");

        return await CompleteLoginAsync(user, rememberMe: false, ipAddress, userAgent);
    }

    // ════════════════════════════════════════════════════════════════════════
    // PASSWORD RESET
    // ════════════════════════════════════════════════════════════════════════

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        try
        {
            var user = await _unitOfWork.Users.GetByEmailAsync(dto.Email);
            if (user == null)
            {
                _logger.LogInformation("Password reset requested for unknown email: {Email}", dto.Email);
                return true;
            }

            var existing = await _unitOfWork.Repository<UserVerificationToken>()
                .FindAsync(t => t.UserId == user.Id && t.TokenType == "PASSWORD_RESET" && !t.IsUsed);
            foreach (var t in existing)
            {
                t.IsUsed = true;
                await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(t);
            }

            var token = new UserVerificationToken
            {
                UserId    = user.Id,
                Token     = GenerateSecureToken(),
                TokenType = "PASSWORD_RESET",
                ExpiresAt = DateTime.UtcNow.AddHours(1),
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<UserVerificationToken>().AddAsync(token);
            await _unitOfWork.SaveChangesAsync();

            await _emailService.SendPasswordResetEmailAsync(user.Email, token.Token);
            _logger.LogInformation("Password reset email sent to: {Email}", dto.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing forgot password for {Email}", dto.Email);
        }
        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var vt = await _unitOfWork.Repository<UserVerificationToken>()
            .FirstOrDefaultAsync(t => t.Token == dto.Token && t.TokenType == "PASSWORD_RESET" && !t.IsUsed);

        if (vt == null)            throw new InvalidOperationException("Invalid or already used reset token.");
        if (vt.ExpiresAt < DateTime.UtcNow) throw new InvalidOperationException("Reset token has expired.");

        var user = await _unitOfWork.Users.GetByIdAsync(vt.UserId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.PasswordHash      = HashPassword(dto.NewPassword);
        user.UpdatedAt         = DateTime.UtcNow;
        user.PasswordChangedAt = DateTime.UtcNow;
        vt.IsUsed              = true;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(vt);

        // Step 10: revoke all sessions after password reset
        await RevokeAllUserSessionsAsync(user.Id, "PasswordReset");

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Password reset for user {UserId}", user.Id);
        return true;
    }

    public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        if (!VerifyPassword(dto.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedAccessException("Current password is incorrect.");

        user.PasswordHash      = HashPassword(dto.NewPassword);
        user.UpdatedAt         = DateTime.UtcNow;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.MustChangePassword = false;

        await _unitOfWork.Users.UpdateAsync(user);

        // Step 10: revoke all sessions on password change
        await RevokeAllUserSessionsAsync(userId, "PasswordChanged");

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Password changed for user {UserId}", userId);

        _ = Task.Run(async () =>
        {
            try
            {
                await _notificationService.SendAsync(userId, "Password Changed",
                    "Your password was changed. If you did not do this, contact support immediately.",
                    "WARNING", "pi pi-lock");
                if (!string.IsNullOrEmpty(user.Email))
                    await _emailService.SendPasswordChangedEmailAsync(user.Email, user.Username);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Post-password-change notification failed for {UserId}", userId); }
        });

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════
    // PASSWORD CHANGE VIA OTP
    // ════════════════════════════════════════════════════════════════════════

    public async Task<bool> SendPasswordChangeOtpAsync(int userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null)                         throw new KeyNotFoundException("User not found.");
        if (string.IsNullOrEmpty(user.Email))     throw new InvalidOperationException("No email address registered.");

        var existing = await _unitOfWork.Repository<UserVerificationToken>()
            .FindAsync(t => t.UserId == userId && t.TokenType == "PASSWORD_CHANGE_OTP" && !t.IsUsed);
        foreach (var t in existing) { t.IsUsed = true; await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(t); }

        var otp = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        await _unitOfWork.Repository<UserVerificationToken>().AddAsync(new UserVerificationToken
        {
            UserId    = userId,
            Token     = otp,
            TokenType = "PASSWORD_CHANGE_OTP",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            CreatedAt = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendPasswordChangeOtpEmailAsync(user.Email, user.Username, otp);
        _logger.LogInformation("Password change OTP sent to user {UserId}", userId);
        return true;
    }

    public async Task<bool> ChangePasswordByOtpAsync(int userId, ChangePasswordByOtpDto dto)
    {
        var otpToken = await _unitOfWork.Repository<UserVerificationToken>()
            .FirstOrDefaultAsync(t => t.UserId == userId && t.Token == dto.OtpCode
                                   && t.TokenType == "PASSWORD_CHANGE_OTP" && !t.IsUsed);

        if (otpToken == null)                       throw new InvalidOperationException("Invalid OTP code.");
        if (otpToken.ExpiresAt < DateTime.UtcNow)  throw new InvalidOperationException("OTP has expired.");

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.PasswordHash      = HashPassword(dto.NewPassword);
        user.UpdatedAt         = DateTime.UtcNow;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.MustChangePassword = false;
        otpToken.IsUsed        = true;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(otpToken);

        // Step 10: revoke all sessions
        await RevokeAllUserSessionsAsync(userId, "PasswordChangedViaOtp");

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Password changed via OTP for user {UserId}", userId);

        _ = Task.Run(async () =>
        {
            try
            {
                await _notificationService.SendAsync(userId, "Password Changed",
                    "Your password was changed via email OTP. If you did not do this, contact support immediately.",
                    "WARNING", "pi pi-lock");
                if (!string.IsNullOrEmpty(user.Email))
                    await _emailService.SendPasswordChangedEmailAsync(user.Email, user.Username);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Post-OTP-password-change notification failed for {UserId}", userId); }
        });

        return true;
    }

    // ════════════════════════════════════════════════════════════════════════
    // EMAIL CONFIRMATION
    // ════════════════════════════════════════════════════════════════════════

    public async Task<bool> ConfirmEmailAsync(ConfirmEmailDto dto)
    {
        var vt = await _unitOfWork.Repository<UserVerificationToken>()
            .FirstOrDefaultAsync(t => t.Token == dto.Token && t.TokenType == "EMAIL_CONFIRMATION" && !t.IsUsed);

        if (vt == null)                   throw new InvalidOperationException("Invalid or already used confirmation token.");
        if (vt.ExpiresAt < DateTime.UtcNow) throw new InvalidOperationException("Confirmation token has expired.");

        var user = await _unitOfWork.Users.GetByIdAsync(vt.UserId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.IsEmailConfirmed = true;
        user.UpdatedAt        = DateTime.UtcNow;
        vt.IsUsed             = true;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(vt);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Email confirmed for user {UserId}", user.Id);
        return true;
    }

    public async Task<bool> ResendEmailConfirmationAsync(ResendConfirmationDto dto)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(dto.Email);
        if (user == null) return true;
        if (user.IsEmailConfirmed) throw new InvalidOperationException("Email is already confirmed.");

        var old = await _unitOfWork.Repository<UserVerificationToken>()
            .FindAsync(t => t.UserId == user.Id && t.TokenType == "EMAIL_CONFIRMATION" && !t.IsUsed);
        foreach (var t in old) { t.IsUsed = true; await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(t); }

        var token = new UserVerificationToken
        {
            UserId    = user.Id,
            Token     = GenerateSecureToken(),
            TokenType = "EMAIL_CONFIRMATION",
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Repository<UserVerificationToken>().AddAsync(token);
        await _unitOfWork.SaveChangesAsync();

        await _emailService.SendEmailConfirmationAsync(user.Email, token.Token);
        _logger.LogInformation("Confirmation email resent to {Email}", dto.Email);
        return true;
    }

    // ════════════════════════════════════════════════════════════════════════
    // STEP 11: TWO-FACTOR AUTHENTICATION (TOTP)
    // ════════════════════════════════════════════════════════════════════════

    public async Task<TwoFactorSetupDto> Generate2FASetupAsync(int userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        // Invalidate any previous pending setup
        var prev = await _unitOfWork.Repository<UserVerificationToken>()
            .FindAsync(t => t.UserId == userId && t.TokenType == "2FA_SETUP" && !t.IsUsed);
        foreach (var t in prev) { t.IsUsed = true; await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(t); }

        var secret = TotpHelper.GenerateSecret();

        await _unitOfWork.Repository<UserVerificationToken>().AddAsync(new UserVerificationToken
        {
            UserId    = userId,
            Token     = secret,           // temporarily store secret until confirmed
            TokenType = "2FA_SETUP",
            ExpiresAt = DateTime.UtcNow.AddMinutes(10),
            CreatedAt = DateTime.UtcNow
        });
        await _unitOfWork.SaveChangesAsync();

        return new TwoFactorSetupDto
        {
            Secret    = secret,
            QrCodeUri = TotpHelper.GetTotpUri(secret, user.Email, "Enterprise Admin")
        };
    }

    public async Task<bool> Enable2FAAsync(int userId, string code)
    {
        var setupToken = await _unitOfWork.Repository<UserVerificationToken>()
            .FirstOrDefaultAsync(t => t.UserId == userId && t.TokenType == "2FA_SETUP" && !t.IsUsed);

        if (setupToken == null || setupToken.ExpiresAt < DateTime.UtcNow)
            throw new InvalidOperationException("2FA setup expired. Please start over.");

        if (!TotpHelper.VerifyCode(setupToken.Token, code))
            throw new UnauthorizedAccessException("Invalid 2FA code. Check your authenticator and try again.");

        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        user.TwoFactorSecret    = setupToken.Token;
        user.IsTwoFactorEnabled = true;
        user.UpdatedAt          = DateTime.UtcNow;
        setupToken.IsUsed       = true;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(setupToken);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("2FA enabled for user {UserId}", userId);
        return true;
    }

    public async Task<bool> Disable2FAAsync(int userId, string password)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");
        if (!VerifyPassword(password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid password.");

        user.IsTwoFactorEnabled = false;
        user.TwoFactorSecret    = null;
        user.UpdatedAt          = DateTime.UtcNow;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("2FA disabled for user {UserId}", userId);
        return true;
    }

    public async Task<LoginResponseDto> Verify2FALoginAsync(TwoFactorVerifyLoginDto dto, string ipAddress, string userAgent)
    {
        var tokenRecord = await _unitOfWork.Repository<UserVerificationToken>()
            .FirstOrDefaultAsync(t => t.Token == dto.TwoFactorToken && t.TokenType == "2FA_LOGIN" && !t.IsUsed);

        if (tokenRecord == null)
            throw new UnauthorizedAccessException("Invalid or expired 2FA session. Please log in again.");
        if (tokenRecord.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("2FA session timed out. Please log in again.");

        var user = await _unitOfWork.Users.GetUserWithRolesAsync(tokenRecord.UserId);
        if (user == null || user.IsActive != true)
            throw new UnauthorizedAccessException("User account is inactive.");

        if (string.IsNullOrEmpty(user.TwoFactorSecret) || !TotpHelper.VerifyCode(user.TwoFactorSecret, dto.Code))
            throw new UnauthorizedAccessException("Invalid 2FA code.");

        tokenRecord.IsUsed = true;
        await _unitOfWork.Repository<UserVerificationToken>().UpdateAsync(tokenRecord);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("2FA verified for user {UserId}", user.Id);
        return await CompleteLoginAsync(user, dto.RememberMe, ipAddress, userAgent);
    }

    // ════════════════════════════════════════════════════════════════════════
    // PRIVATE HELPERS
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Shared final step of login: build JWT + session + refresh token and return response.
    /// Used by LoginAsync, GoogleLoginAsync, and Verify2FALoginAsync.
    /// </summary>
    private async Task<LoginResponseDto> CompleteLoginAsync(User user, bool rememberMe, string ipAddress, string userAgent)
    {
        _logger.LogInformation("Completing login for userId: {UserId}", user.Id);

        var permissions        = await _unitOfWork.Users.GetUserPermissionsAsync(user.Id);
        var permissionList     = permissions?.ToList() ?? new List<string>();
        var menuPermissionsData = await _unitOfWork.Users.GetUserMenuPermissionsAsync(user.Id);
        var menuPermissions    = menuPermissionsData.Select(mp => new MenuPermissionDto
        {
            MenuId      = mp.MenuId,
            MenuTitle   = mp.MenuTitle,
            MenuUrl     = mp.MenuUrl,
            MenuIcon    = mp.MenuIcon,
            Permissions = mp.Permissions
        }).ToList();

        // Reload with roles if not already loaded
        var roles = user.UserRoleUsers?
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role.Name)
            .ToList() ?? new List<string>();

        if (!roles.Any())
        {
            var reloaded = await _unitOfWork.Users.GetUserWithRolesAsync(user.Id);
            roles = reloaded?.UserRoleUsers?
                .Where(ur => ur.Role != null)
                .Select(ur => ur.Role.Name)
                .ToList() ?? new List<string>();
        }

        // Step 13: rememberMe — different expiry durations
        var jwtExpireMinutes       = rememberMe ? _rememberMeExpireMinutes     : _jwtExpireMinutes;
        var refreshExpireDays      = rememberMe ? _rememberMeRefreshExpireDays : _refreshTokenExpireDays;

        var token     = GenerateJwtToken(user, roles, permissionList, jwtExpireMinutes);
        var expiresAt = DateTime.UtcNow.AddMinutes(jwtExpireMinutes);

        await _unitOfWork.Repository<UserSession>().AddAsync(new UserSession
        {
            UserId         = user.Id,
            SessionToken   = Guid.NewGuid().ToString(),
            IpAddress      = ipAddress,
            UserAgent      = userAgent,
            ExpiresAt      = expiresAt,
            IsActive       = true,
            LastActivityAt = DateTime.UtcNow
        });

        var refreshToken = new RefreshToken
        {
            UserId      = user.Id,
            Token       = GenerateSecureToken(),
            ExpiresAt   = DateTime.UtcNow.AddDays(refreshExpireDays),
            CreatedAt   = DateTime.UtcNow,
            CreatedByIp = ipAddress
        };
        await _unitOfWork.Repository<RefreshToken>().AddAsync(refreshToken);

        user.LastLoginAt        = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.LockedUntil        = null;
        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("User {Username} logged in. Roles: {Roles}", user.Username, string.Join(", ", roles));

        return new LoginResponseDto
        {
            UserId                = user.Id,
            Username              = user.Username,
            Email                 = user.Email,
            Token                 = token,
            RefreshToken          = refreshToken.Token,
            ExpiresAt             = expiresAt,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt,
            CountryCode           = user.CountryCode,
            LanguageCode          = user.LanguageCode,
            Roles                 = roles,
            Permissions           = permissionList,
            MenuPermissions       = menuPermissions,
            MustChangePassword    = user.MustChangePassword  // Step 12
        };
    }

    private string GenerateJwtToken(User user, List<string> roles, IEnumerable<string> flatPermissions, int expireMinutes)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,  user.Id.ToString()),
            new("userId",                     user.Id.ToString()),
            new(ClaimTypes.Name,              user.Username),
            new(ClaimTypes.Email,             user.Email),
            new(JwtRegisteredClaimNames.Jti,  Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,  DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        if (!string.IsNullOrEmpty(user.CountryCode))  claims.Add(new("countryCode",  user.CountryCode));
        if (!string.IsNullOrEmpty(user.LanguageCode)) claims.Add(new("languageCode", user.LanguageCode));

        // ⚠ KEEP THE JWT SMALL AND CONSTANT-SIZE. Only bounded, flat data goes in the token:
        //   • roles (a handful) and flat permission TYPES (max ≈ 15 = PermissionType enum count), de-duped.
        // NEVER add per-menu / per-permission scoped claims here. With many menus the token would
        // exceed the HTTP header size limit (Kestrel MaxRequestHeadersTotalSize) → 431/400 errors,
        // and blow the SignalR access_token query-string length limit.
        // Menu-scoped permissions live in the login response body (frontend localStorage) and are
        // enforced server-side via DB + IMemoryCache (see RequireMenuUrlPermission), NOT via the token.
        claims.AddRange(roles.Distinct().Select(r           => new Claim(ClaimTypes.Role, r)));
        claims.AddRange(flatPermissions.Distinct().Select(p => new Claim("permission",   p)));

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwtToken = new JwtSecurityToken(
            issuer:             _config["Jwt:Issuer"],
            audience:           _config["Jwt:Audience"],
            claims:             claims,
            expires:            DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(jwtToken);
    }

    private static string HashPassword(string password)    => BCrypt.Net.BCrypt.HashPassword(password);
    private static bool   VerifyPassword(string p, string h) => BCrypt.Net.BCrypt.Verify(p, h);

    private static string GenerateSecureToken()
    {
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    /// <summary>
    /// Step 3, 10, 15: Revokes all active sessions and refresh tokens for a user.
    /// Call on logout, password change, and password reset.
    /// </summary>
    private async Task RevokeAllUserSessionsAsync(int userId, string reason)
    {
        var sessions = await _unitOfWork.Repository<UserSession>()
            .FindAsync(s => s.UserId == userId && s.IsActive == true);
        foreach (var s in sessions)
        {
            s.IsActive = false;
            await _unitOfWork.Repository<UserSession>().UpdateAsync(s);
        }

        var tokens = await _unitOfWork.Repository<RefreshToken>()
            .FindAsync(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > DateTime.UtcNow);
        foreach (var rt in tokens)
        {
            rt.RevokedAt    = DateTime.UtcNow;
            rt.RevokeReason = reason;
            await _unitOfWork.Repository<RefreshToken>().UpdateAsync(rt);
        }
    }

    // ── Google OAuth helpers ──────────────────────────────────────────────────

    private async Task<Dictionary<string, string>> VerifyGoogleTokenAsync(string idToken)
    {
        using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var url      = $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}";
        var response = await http.GetAsync(url);
        if (!response.IsSuccessStatusCode)
            throw new UnauthorizedAccessException("Google ID token verification failed.");

        var json   = await response.Content.ReadAsStringAsync();
        var doc    = JsonDocument.Parse(json);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in doc.RootElement.EnumerateObject())
            result[prop.Name] = prop.Value.ToString();
        return result;
    }

    private async Task<string> GenerateUniqueUsernameAsync(string email)
    {
        var baseUsername = email.Split('@')[0].Replace(".", "_").Replace("+", "_").ToLowerInvariant();
        if (baseUsername.Length > 40) baseUsername = baseUsername[..40];

        var candidate = baseUsername;
        var suffix    = 1;
        while (await _unitOfWork.Users.GetByUsernameAsync(candidate) != null)
        {
            candidate = $"{baseUsername}_{suffix++}";
            if (suffix > 9999) candidate = Guid.NewGuid().ToString("N")[..15];
        }
        return candidate;
    }
}
