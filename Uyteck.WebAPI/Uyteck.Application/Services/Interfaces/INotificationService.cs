using Uyteck.Application.DTOs.Notification;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// In-app notification service.
/// Saves to DB and pushes real-time via SignalR.
/// </summary>
public interface INotificationService
{
    // ── Send ──────────────────────────────────────────────────────────────────

    /// <summary>Send a notification to a specific user.</summary>
    Task SendAsync(
        int     userId,
        string  title,
        string  message,
        string  type      = "INFO",
        string? actionUrl = null,
        string? icon      = null);

    /// <summary>Broadcast a notification to ALL connected users.</summary>
    Task BroadcastAsync(
        string  title,
        string  message,
        string  type = "SYSTEM",
        string? icon = null);

    // ── Read ──────────────────────────────────────────────────────────────────

    /// <summary>Get paginated notifications for a user (newest first).</summary>
    Task<NotificationPagedResult> GetUserNotificationsAsync(
        int userId,
        int page     = 1,
        int pageSize = 20);

    /// <summary>Returns the number of unread notifications for the user.</summary>
    Task<int> GetUnreadCountAsync(int userId);

    // ── Actions ───────────────────────────────────────────────────────────────

    /// <summary>Mark a single notification as read.</summary>
    Task<bool> MarkAsReadAsync(int notificationId, int userId);

    /// <summary>Mark all unread notifications as read for the user.</summary>
    Task<bool> MarkAllAsReadAsync(int userId);

    /// <summary>Soft-delete a notification.</summary>
    Task<bool> DeleteAsync(int notificationId, int userId);
}
