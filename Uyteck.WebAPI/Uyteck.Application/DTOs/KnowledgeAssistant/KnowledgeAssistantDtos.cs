namespace Uyteck.Application.DTOs.KnowledgeAssistant;

// ─── Request DTOs ──────────────────────────────────────────────────────────────

/// <summary>
/// Sent by the frontend for each chat message.
/// SessionId is null for the first message (creates a new session).
/// </summary>
public record ChatRequestDto(int? SessionId, string Message);

// ─── Response DTOs ─────────────────────────────────────────────────────────────

/// <summary>
/// Full AI response including session context and follow-up suggestions.
/// </summary>
public record ChatResponseDto(
    int SessionId,
    string SessionTitle,
    string Message,
    List<string> SuggestedQuestions,
    int TokensUsed,
    int ResponseTimeMs);

/// <summary>
/// Summary of a chat session for the sidebar list.
/// </summary>
public record ChatSessionSummaryDto(
    int Id,
    string Title,
    DateTime LastMessageAt,
    int MessageCount);

/// <summary>
/// Full session detail with all messages.
/// </summary>
public record ChatSessionDetailDto(
    int Id,
    string Title,
    List<ChatMessageDto> Messages);

/// <summary>
/// A single chat message (user or assistant).
/// </summary>
public record ChatMessageDto(
    int Id,
    string Role,
    string Content,
    DateTime CreatedAt,
    int? ResponseTimeMs);

/// <summary>
/// Result of a full vector rebuild operation.
/// </summary>
public record VectorRebuildResultDto(
    int Processed,
    int Failed,
    string Message);
