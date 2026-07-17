// ============================================
// KnowledgeAssistantController.cs
// AI-Powered Vector Knowledge Assistant API
// ============================================
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.KnowledgeAssistant;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Interfaces;
using Uyteck.WebAPI.Attributes;

namespace Uyteck.WebAPI.Controllers;

/// <summary>
/// Endpoints for the AI Knowledge Assistant powered by pgvector + Ollama + Gemini.
/// All endpoints require JWT authentication.
/// </summary>
[ApiController]
[Route("api/ai")]
[Authorize]
public class KnowledgeAssistantController : ControllerBase
{
    private readonly IKnowledgeAssistantService _knowledgeAssistantService;
    private readonly IChatSessionService _chatSessionService;
    private readonly IVectorSyncService _vectorSyncService;
    private readonly ILogger<KnowledgeAssistantController> _logger;

    public KnowledgeAssistantController(
        IKnowledgeAssistantService knowledgeAssistantService,
        IChatSessionService chatSessionService,
        IVectorSyncService vectorSyncService,
        ILogger<KnowledgeAssistantController> logger)
    {
        _knowledgeAssistantService = knowledgeAssistantService;
        _chatSessionService = chatSessionService;
        _vectorSyncService = vectorSyncService;
        _logger = logger;
    }

    // ─── Chat Endpoints ───────────────────────────────────────────────────────

    /// <summary>
    /// Send a message to the AI Knowledge Assistant and get a RAG-powered response.
    /// Creates a new session if SessionId is null.
    /// Requires READ permission on any menu.
    /// </summary>
    [HttpPost("chat")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ChatResponseDto>>> Chat(
        [FromBody] ChatRequestDto request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new ApiResponse<ChatResponseDto>
            {
                Success = false,
                Message = "Message cannot be empty"
            });
        }

        var userId = GetCurrentUserId();
        if (userId == 0)
        {
            return Unauthorized(new ApiResponse<ChatResponseDto>
            {
                Success = false,
                Message = "User identity not found"
            });
        }

        try
        {
            var response = await _knowledgeAssistantService.ChatAsync(
                userId,
                request.SessionId,
                request.Message.Trim(),
                ct);

            return Ok(new ApiResponse<ChatResponseDto>
            {
                Success = true,
                Message = "Response generated successfully",
                Data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat failed for user {UserId}", userId);
            return StatusCode(500, new ApiResponse<ChatResponseDto>
            {
                Success = false,
                Message = "An error occurred while processing your request. Please try again."
            });
        }
    }

    // ─── Session Endpoints ────────────────────────────────────────────────────

    /// <summary>
    /// Get all chat sessions for the current user (most recent first).
    /// </summary>
    [HttpGet("sessions")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ChatSessionSummaryDto>>>> GetSessions()
    {
        var userId = GetCurrentUserId();
        if (userId == 0) return Unauthorized();

        try
        {
            var sessions = await _chatSessionService.GetUserSessionsAsync(userId);

            return Ok(new ApiResponse<List<ChatSessionSummaryDto>>
            {
                Success = true,
                Message = "Sessions retrieved successfully",
                Data = sessions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve sessions for user {UserId}", userId);
            return StatusCode(500, new ApiResponse<List<ChatSessionSummaryDto>>
            {
                Success = false,
                Message = "Failed to retrieve sessions"
            });
        }
    }

    /// <summary>
    /// Get the full message history for a specific chat session.
    /// Only returns sessions that belong to the current user.
    /// </summary>
    [HttpGet("sessions/{id:int}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ChatSessionDetailDto>>> GetSession(int id)
    {
        var userId = GetCurrentUserId();
        if (userId == 0) return Unauthorized();

        try
        {
            var session = await _chatSessionService.GetSessionDetailAsync(id, userId);

            return Ok(new ApiResponse<ChatSessionDetailDto>
            {
                Success = true,
                Message = "Session retrieved successfully",
                Data = session
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ChatSessionDetailDto>
            {
                Success = false,
                Message = $"Session {id} not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve session {SessionId} for user {UserId}", id, userId);
            return StatusCode(500, new ApiResponse<ChatSessionDetailDto>
            {
                Success = false,
                Message = "Failed to retrieve session"
            });
        }
    }

    /// <summary>
    /// Delete (soft-delete) a chat session.
    /// Only the session owner can delete their session.
    /// </summary>
    [HttpDelete("sessions/{id:int}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteSession(int id)
    {
        var userId = GetCurrentUserId();
        if (userId == 0) return Unauthorized();

        try
        {
            await _chatSessionService.DeleteSessionAsync(id, userId);

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Session deleted successfully",
                Data = true
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool>
            {
                Success = false,
                Message = $"Session {id} not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete session {SessionId} for user {UserId}", id, userId);
            return StatusCode(500, new ApiResponse<bool>
            {
                Success = false,
                Message = "Failed to delete session"
            });
        }
    }

    // ─── Admin Endpoints ──────────────────────────────────────────────────────

    /// <summary>
    /// Rebuild all vector embeddings for Users, Roles, Menus, and MenuCategories.
    /// Long-running operation — runs in background and returns immediately.
    /// Requires UPDATE permission (admin-level operation).
    /// </summary>
    [HttpPost("rebuild-vectors")]
    [RequirePermission(PermissionType.UPDATE)]
    public ActionResult<ApiResponse<VectorRebuildResultDto>> RebuildVectors()
    {
        var userId = GetCurrentUserId();
        _logger.LogInformation("Vector rebuild initiated by user {UserId}", userId);

        // Fire and forget — runs in background
        _ = Task.Run(async () =>
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(10));
                await _vectorSyncService.RebuildAllVectorsAsync(cts.Token);
                _logger.LogInformation("Vector rebuild completed successfully (initiated by user {UserId})", userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Vector rebuild failed (initiated by user {UserId})", userId);
            }
        });

        return Accepted(new ApiResponse<VectorRebuildResultDto>
        {
            Success = true,
            Message = "Vector rebuild started in the background. This may take a few minutes.",
            Data = new VectorRebuildResultDto(0, 0, "Rebuild started in background")
        });
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;
    }
}
