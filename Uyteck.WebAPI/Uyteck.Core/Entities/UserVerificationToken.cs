using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Uyteck.Core.Entities;

/// <summary>
/// Stores one-time tokens for password reset and email confirmation.
/// One table handles both — differentiated by TokenType.
/// </summary>
[Table("user_verification_tokens")]
public class UserVerificationToken
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Required]
    [Column("token")]
    [StringLength(128)]
    public string Token { get; set; } = null!;

    /// <summary>"PASSWORD_RESET" | "EMAIL_CONFIRMATION"</summary>
    [Required]
    [Column("token_type")]
    [StringLength(30)]
    public string TokenType { get; set; } = null!;

    [Column("expires_at", TypeName = "timestamp without time zone")]
    public DateTime ExpiresAt { get; set; }

    [Column("is_used")]
    public bool IsUsed { get; set; } = false;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;
}
