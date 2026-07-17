// ============================================
// User.Extensions.cs
// Extended fields for the User entity.
// ============================================
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Uyteck.Core.Entities;

public partial class User
{
    /// <summary>True once the user has clicked the confirmation link in their email.</summary>
    [Column("is_email_confirmed")]
    public bool IsEmailConfirmed { get; set; } = true;

    /// <summary>Phone number (E.164 format recommended).</summary>
    [Column("phone_number")]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    /// <summary>Whether phone has been verified via OTP.</summary>
    [Column("is_phone_confirmed")]
    public bool IsPhoneConfirmed { get; set; } = false;

    /// <summary>Date of birth for age-based features.</summary>
    [Column("date_of_birth", TypeName = "date")]
    public DateOnly? DateOfBirth { get; set; }

    /// <summary>M = Male, F = Female, O = Other, null = not specified.</summary>
    [Column("gender")]
    [StringLength(1)]
    public string? Gender { get; set; }

    /// <summary>Address line 1.</summary>
    [Column("address_line1")]
    [StringLength(200)]
    public string? AddressLine1 { get; set; }

    /// <summary>Address line 2 (apartment, suite, etc.).</summary>
    [Column("address_line2")]
    [StringLength(200)]
    public string? AddressLine2 { get; set; }

    /// <summary>City name.</summary>
    [Column("city")]
    [StringLength(100)]
    public string? City { get; set; }

    /// <summary>State / Province.</summary>
    [Column("state")]
    [StringLength(100)]
    public string? State { get; set; }

    /// <summary>Postal / ZIP code.</summary>
    [Column("postal_code")]
    [StringLength(20)]
    public string? PostalCode { get; set; }

    /// <summary>Timezone string e.g. "Asia/Dhaka".</summary>
    [Column("timezone")]
    [StringLength(50)]
    public string? Timezone { get; set; }

    /// <summary>Number of failed login attempts (resets on success).</summary>
    [Column("failed_login_attempts")]
    public int FailedLoginAttempts { get; set; } = 0;

    /// <summary>Account locked until this datetime (UTC). Null = not locked.</summary>
    [Column("locked_until", TypeName = "timestamp without time zone")]
    public DateTime? LockedUntil { get; set; }

    /// <summary>Whether two-factor authentication is enabled.</summary>
    [Column("is_two_factor_enabled")]
    public bool IsTwoFactorEnabled { get; set; } = false;

    /// <summary>Two-factor authenticator secret key (TOTP).</summary>
    [Column("two_factor_secret")]
    [StringLength(256)]
    public string? TwoFactorSecret { get; set; }

    /// <summary>Password last changed timestamp (UTC).</summary>
    [Column("password_changed_at", TypeName = "timestamp without time zone")]
    public DateTime? PasswordChangedAt { get; set; }

    /// <summary>Whether the user must change password on next login.</summary>
    [Column("must_change_password")]
    public bool MustChangePassword { get; set; } = false;

    /// <summary>Notes added by admins about this user.</summary>
    [Column("notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Navigation: refresh tokens belonging to this user.</summary>
    [InverseProperty("User")]
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    /// <summary>Navigation: notifications for this user.</summary>
    [InverseProperty("User")]
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
