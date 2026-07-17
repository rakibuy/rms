using Uyteck.Application.DTOs.KnowledgeAssistant;
using Uyteck.Core.Entities;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Manages chat session lifecycle: create, retrieve, list, and delete.
/// All operations validate user ownership to prevent cross-user data access.
/// </summary>
public interface IChatSessionService
{
    /// <summary>
    /// Get a list of all sessions for a user (most recent first).
    /// </summary>
    Task<List<ChatSessionSummaryDto>> GetUserSessionsAsync(int userId);

    /// <summary>
    /// Get full session details including all messages.
    /// Validates that the session belongs to the requesting user.
    /// </summary>
    Task<ChatSessionDetailDto> GetSessionDetailAsync(int sessionId, int userId);

    /// <summary>
    /// Soft-delete a session and all its messages.
    /// Validates ownership before deleting.
    /// </summary>
    Task DeleteSessionAsync(int sessionId, int userId);

    /// <summary>
    /// Get an existing session by ID, or create a new one for the user.
    /// Validates ownership if sessionId is provided.
    /// </summary>
    Task<ChatSession> GetOrCreateSessionAsync(int userId, int? sessionId);
}
