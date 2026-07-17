using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>
/// In-app notifications for users.
/// Supports system alerts, role/module assignments, approval requests, etc.
/// </summary>
[Table("notifications")]
[Index("UserId", Name = "idx_notifications_user_id")]
[Index("IsRead", Name = "idx_notifications_is_read")]
[Index("CreatedAt", Name = "idx_notifications_created_at")]
public class Notification
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Target user (null = broadcast to all).</summary>
    [Column("user_id")]
    public int? UserId { get; set; }

    /// <summary>Notification title / subject.</summary>
    [Column("title")]
    [StringLength(200)]
    public string Title { get; set; } = null!;

    /// <summary>Full notification body.</summary>
    [Column("message")]
    [StringLength(2000)]
    public string Message { get; set; } = null!;

    /// <summary>Category: INFO, WARNING, ERROR, SUCCESS, SYSTEM.</summary>
    [Column("notification_type")]
    [StringLength(20)]
    public string NotificationType { get; set; } = "INFO";

    /// <summary>Optional deep-link URL the notification points to.</summary>
    [Column("action_url")]
    [StringLength(500)]
    public string? ActionUrl { get; set; }

    /// <summary>Optional icon CSS class or URL.</summary>
    [Column("icon")]
    [StringLength(100)]
    public string? Icon { get; set; }

    [Column("is_read")]
    public bool IsRead { get; set; } = false;

    [Column("read_at", TypeName = "timestamp without time zone")]
    public DateTime? ReadAt { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Notifications")]
    public virtual User? User { get; set; }
}
