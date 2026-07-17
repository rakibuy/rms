using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Uyteck.Core.Entities;

/// <summary>
/// Represents a conversation session between a user and the AI Knowledge Assistant.
/// Sessions group related messages together and track context.
/// </summary>
[Table("chat_sessions")]
public class ChatSession
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    /// <summary>Auto-generated title from the first user message (summarized by Gemini)</summary>
    [Column("title")]
    [StringLength(200)]
    public string Title { get; set; } = "New Chat";

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("last_message_at")]
    public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;

    [InverseProperty("Session")]
    public virtual List<ChatMessage> Messages { get; set; } = [];
}
