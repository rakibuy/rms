using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Uyteck.Core.Entities;

/// <summary>
/// An individual message within a ChatSession.
/// Role is "user" for human messages or "assistant" for AI responses.
/// </summary>
[Table("chat_messages")]
public class ChatMessage
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("session_id")]
    public int SessionId { get; set; }

    /// <summary>"user" or "assistant"</summary>
    [Column("role")]
    [StringLength(20)]
    public string Role { get; set; } = "";

    [Column("content")]
    public string Content { get; set; } = "";

    /// <summary>JSON array of VectorDocument IDs used as context for AI response</summary>
    [Column("context_doc_ids")]
    public string? ContextDocIds { get; set; }

    /// <summary>Number of tokens used in the Gemini API call (assistant messages only)</summary>
    [Column("tokens_used")]
    public int? TokensUsed { get; set; }

    /// <summary>Time in milliseconds to generate this response</summary>
    [Column("response_time_ms")]
    public int? ResponseTimeMs { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("SessionId")]
    public virtual ChatSession Session { get; set; } = null!;
}
