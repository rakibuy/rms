using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.KnowledgeAssistant;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Manages chat session lifecycle: create, retrieve, list, and delete.
/// All operations validate user ownership to prevent cross-user data access.
/// </summary>
public class ChatSessionService : IChatSessionService
{
    private readonly IDbContextAccessor _dbAccessor;
    private readonly ILogger<ChatSessionService> _logger;

    public ChatSessionService(IDbContextAccessor dbAccessor, ILogger<ChatSessionService> logger)
    {
        _dbAccessor = dbAccessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<List<ChatSessionSummaryDto>> GetUserSessionsAsync(int userId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var sessions = await ctx.Set<ChatSession>()
            .Where(s => s.UserId == userId && s.IsActive)
            .Select(s => new ChatSessionSummaryDto(
                s.Id,
                s.Title,
                s.LastMessageAt,
                s.Messages.Count
            ))
            .OrderByDescending(s => s.LastMessageAt)
            .ToListAsync();

        return sessions;
    }

    /// <inheritdoc />
    public async Task<ChatSessionDetailDto> GetSessionDetailAsync(int sessionId, int userId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var session = await ctx.Set<ChatSession>()
            .Include(s => s.Messages.OrderBy(m => m.CreatedAt))
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId && s.IsActive)
            ?? throw new KeyNotFoundException($"Session {sessionId} not found for user {userId}");

        var messages = session.Messages.Select(m => new ChatMessageDto(
            m.Id,
            m.Role,
            m.Content,
            m.CreatedAt,
            m.ResponseTimeMs
        )).ToList();

        return new ChatSessionDetailDto(session.Id, session.Title, messages);
    }

    /// <inheritdoc />
    public async Task DeleteSessionAsync(int sessionId, int userId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var session = await ctx.Set<ChatSession>()
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId)
            ?? throw new KeyNotFoundException($"Session {sessionId} not found for user {userId}");

        // Soft delete — mark inactive instead of hard delete to preserve audit trail
        session.IsActive = false;
        await ctx.SaveChangesAsync();

        _logger.LogInformation("User {UserId} deleted chat session {SessionId}", userId, sessionId);
    }

    /// <inheritdoc />
    public async Task<ChatSession> GetOrCreateSessionAsync(int userId, int? sessionId)
    {
        var ctx = _dbAccessor.GetDbContext();

        if (sessionId.HasValue)
        {
            var existing = await ctx.Set<ChatSession>()
                .FirstOrDefaultAsync(s => s.Id == sessionId.Value && s.UserId == userId && s.IsActive);

            if (existing != null)
                return existing;

            _logger.LogWarning("Session {SessionId} not found for user {UserId}, creating new session", sessionId, userId);
        }

        // Create new session
        var session = new ChatSession
        {
            UserId = userId,
            Title = "New Chat",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastMessageAt = DateTime.UtcNow
        };

        await ctx.Set<ChatSession>().AddAsync(session);
        await ctx.SaveChangesAsync();

        _logger.LogDebug("Created new chat session {SessionId} for user {UserId}", session.Id, userId);
        return session;
    }
}
