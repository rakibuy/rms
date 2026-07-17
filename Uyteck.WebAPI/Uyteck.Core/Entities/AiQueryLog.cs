using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Uyteck.Core.Entities;

/// <summary>
/// Audit/performance log for every AI query processed by the Knowledge Assistant.
/// Used for monitoring, debugging, and analytics.
/// </summary>
[Table("ai_query_logs")]
public class AiQueryLog
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("user_id")]
    public int? UserId { get; set; }

    [Column("session_id")]
    public int? SessionId { get; set; }

    [Column("query")]
    public string Query { get; set; } = "";

    [Column("response")]
    public string? Response { get; set; }

    /// <summary>Time in ms to call Ollama embedding API</summary>
    [Column("embedding_time_ms")]
    public int? EmbeddingTimeMs { get; set; }

    /// <summary>Time in ms to execute pgvector similarity search</summary>
    [Column("search_time_ms")]
    public int? SearchTimeMs { get; set; }

    /// <summary>Time in ms to get Gemini AI response</summary>
    [Column("ai_response_time_ms")]
    public int? AiResponseTimeMs { get; set; }

    /// <summary>Total end-to-end time in ms</summary>
    [Column("total_time_ms")]
    public int? TotalTimeMs { get; set; }

    [Column("tokens_used")]
    public int? TokensUsed { get; set; }

    [Column("is_success")]
    public bool IsSuccess { get; set; }

    [Column("error_message")]
    public string? ErrorMessage { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
