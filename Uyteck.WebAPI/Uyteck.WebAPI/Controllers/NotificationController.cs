using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

/// <summary>
/// REST endpoints for in-app notifications.
/// All endpoints require authentication — each user can only access their own notifications.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationController> _logger;

    public NotificationController(
        INotificationService notificationService,
        ILogger<NotificationController> logger)
    {
        _notificationService = notificationService;
        _logger              = logger;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private int CurrentUserId =>
        int.Parse(User.FindFirst("userId")?.Value ?? "0");

    // ─── GET /api/notification ────────────────────────────────────────────────

    /// <summary>Get paginated notifications for the current user (newest first).</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<NotificationPagedResult>>> GetMyNotifications(
        [FromQuery] int page     = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized();

            var result = await _notificationService.GetUserNotificationsAsync(userId, page, pageSize);

            return Ok(new ApiResponse<NotificationPagedResult>
            {
                Success = true,
                Message = "Notifications retrieved successfully",
                Data    = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving notifications");
            return BadRequest(new ApiResponse<NotificationPagedResult>
            {
                Success = false,
                Message = "Error retrieving notifications"
            });
        }
    }

    // ─── GET /api/notification/unread-count ───────────────────────────────────

    /// <summary>Returns the count of unread notifications (used by the topbar badge).</summary>
    [HttpGet("unread-count")]
    public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount()
    {
        try
        {
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized();

            var count = await _notificationService.GetUnreadCountAsync(userId);

            return Ok(new ApiResponse<int>
            {
                Success = true,
                Data    = count
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving unread count");
            return BadRequest(new ApiResponse<int> { Success = false, Message = "Error" });
        }
    }

    // ─── PUT /api/notification/{id}/read ─────────────────────────────────────

    /// <summary>Mark a single notification as read.</summary>
    [HttpPut("{id:int}/read")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAsRead(int id)
    {
        try
        {
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized();

            var result = await _notificationService.MarkAsReadAsync(id, userId);

            if (!result)
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Notification not found" });

            return Ok(new ApiResponse<bool> { Success = true, Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification {Id} as read", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error" });
        }
    }

    // ─── PUT /api/notification/read-all ──────────────────────────────────────

    /// <summary>Mark ALL unread notifications as read for the current user.</summary>
    [HttpPut("read-all")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAllAsRead()
    {
        try
        {
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized();

            await _notificationService.MarkAllAsReadAsync(userId);

            return Ok(new ApiResponse<bool> { Success = true, Data = true, Message = "All notifications marked as read" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking all notifications as read");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error" });
        }
    }

    // ─── DELETE /api/notification/{id} ───────────────────────────────────────

    /// <summary>Soft-delete a notification.</summary>
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var userId = CurrentUserId;
            if (userId == 0) return Unauthorized();

            var result = await _notificationService.DeleteAsync(id, userId);

            if (!result)
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Notification not found" });

            return Ok(new ApiResponse<bool> { Success = true, Data = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting notification {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error" });
        }
    }

    // ─── POST /api/notification/broadcast (Admin only) ────────────────────────

    /// <summary>
    /// Send a broadcast notification to ALL users.
    /// Used for system announcements, maintenance alerts, etc.
    /// </summary>
    [HttpPost("broadcast")]
    public async Task<ActionResult<ApiResponse<bool>>> Broadcast([FromBody] BroadcastNotificationDto dto)
    {
        try
        {
            await _notificationService.BroadcastAsync(dto.Title, dto.Message, dto.Type ?? "SYSTEM", dto.Icon);

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Data    = true,
                Message = "Broadcast notification sent successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending broadcast notification");
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error sending broadcast" });
        }
    }
}

// ─── Request DTOs ─────────────────────────────────────────────────────────────

public class BroadcastNotificationDto
{
    public string  Title   { get; set; } = null!;
    public string  Message { get; set; } = null!;
    public string? Type    { get; set; } = "SYSTEM";
    public string? Icon    { get; set; }
}
