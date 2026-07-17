using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>
/// Stores JWT refresh tokens for each user session.
/// Enables silent token renewal without re-login.
/// </summary>
[Table("refresh_tokens")]
[Index("Token", Name = "refresh_tokens_token_key", IsUnique = true)]
[Index("UserId", Name = "idx_refresh_tokens_user_id")]
public class RefreshToken
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("token")]
    [StringLength(512)]
    public string Token { get; set; } = null!;

    [Column("expires_at", TypeName = "timestamp without time zone")]
    public DateTime ExpiresAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("revoked_at", TypeName = "timestamp without time zone")]
    public DateTime? RevokedAt { get; set; }

    /// <summary>IP address from which this token was issued.</summary>
    [Column("created_by_ip")]
    [StringLength(50)]
    public string? CreatedByIp { get; set; }

    /// <summary>IP address that revoked this token.</summary>
    [Column("revoked_by_ip")]
    [StringLength(50)]
    public string? RevokedByIp { get; set; }

    /// <summary>When a token is rotated, this holds the replacement token value.</summary>
    [Column("replaced_by_token")]
    [StringLength(512)]
    public string? ReplacedByToken { get; set; }

    /// <summary>Reason the token was revoked (logout, rotation, admin action, etc.).</summary>
    [Column("revoke_reason")]
    [StringLength(100)]
    public string? RevokeReason { get; set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt != null;
    public bool IsActive => !IsRevoked && !IsExpired;

    [ForeignKey("UserId")]
    [InverseProperty("RefreshTokens")]
    public virtual User User { get; set; } = null!;
}
