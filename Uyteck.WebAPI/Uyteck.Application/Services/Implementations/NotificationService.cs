using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Saves notifications to the database and pushes them in real-time via INotificationPusher.
/// INotificationPusher is implemented by SignalRNotificationPusher in the WebAPI layer,
/// keeping this service free of any SignalR / WebAPI dependency.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly INotificationPusher           _pusher;
    private readonly IDbContextAccessor            _dbAccessor;
    private readonly ILogger<NotificationService>  _logger;

    public NotificationService(
        INotificationPusher           pusher,
        IDbContextAccessor            dbAccessor,
        ILogger<NotificationService>  logger)
    {
        _pusher     = pusher;
        _dbAccessor = dbAccessor;
        _logger     = logger;
    }

    // ── Send ──────────────────────────────────────────────────────────────────

    public async Task SendAsync(
        int     userId,
        string  title,
        string  message,
        string  type      = "INFO",
        string? actionUrl = null,
        string? icon      = null)
    {
        var saved = await PersistAsync(userId, title, message, type, actionUrl, icon);

        // Fire-and-forget push — if SignalR fails, the notification is still in the DB
        try
        {
            await _pusher.PushToUserAsync(userId, MapToDto(saved));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR push failed for user {UserId} (notification saved to DB).", userId);
        }

        _logger.LogInformation(
            "Notification sent to user {UserId}: [{Type}] {Title}", userId, type, title);
    }

    public async Task BroadcastAsync(
        string  title,
        string  message,
        string  type = "SYSTEM",
        string? icon = null)
    {
        var saved = await PersistAsync(null, title, message, type, null, icon);

        try
        {
            await _pusher.PushToAllAsync(MapToDto(saved));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR broadcast push failed (notification saved to DB).");
        }

        _logger.LogInformation("Broadcast notification sent: [{Type}] {Title}", type, title);
    }

    // ── Read ──────────────────────────────────────────────────────────────────

    public async Task<NotificationPagedResult> GetUserNotificationsAsync(
        int userId,
        int page     = 1,
        int pageSize = 20)
    {
        var db    = (DbContext)_dbAccessor.GetDbContext();
        var query = db.Set<Notification>()
                      .Where(n => !n.IsDeleted && (n.UserId == userId || n.UserId == null))
                      .OrderByDescending(n => n.CreatedAt);

        var totalCount  = await query.CountAsync();
        var unreadCount = await query.CountAsync(n => !n.IsRead);
        var items       = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new NotificationPagedResult
        {
            Items       = items.Select(MapToDto).ToList(),
            TotalCount  = totalCount,
            UnreadCount = unreadCount,
            Page        = page,
            PageSize    = pageSize
        };
    }

    public async Task<int> GetUnreadCountAsync(int userId)
    {
        var db = (DbContext)_dbAccessor.GetDbContext();
        return await db.Set<Notification>()
            .CountAsync(n => !n.IsDeleted && !n.IsRead && (n.UserId == userId || n.UserId == null));
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    public async Task<bool> MarkAsReadAsync(int notificationId, int userId)
    {
        var db           = (DbContext)_dbAccessor.GetDbContext();
        var notification = await db.Set<Notification>()
            .FirstOrDefaultAsync(n =>
                n.Id == notificationId &&
                !n.IsDeleted           &&
                (n.UserId == userId || n.UserId == null));

        if (notification == null) return false;

        notification.IsRead    = true;
        notification.ReadAt    = DateTime.UtcNow;
        notification.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkAllAsReadAsync(int userId)
    {
        var db     = (DbContext)_dbAccessor.GetDbContext();
        var unread = await db.Set<Notification>()
            .Where(n => !n.IsDeleted && !n.IsRead && (n.UserId == userId || n.UserId == null))
            .ToListAsync();

        if (!unread.Any()) return true;

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead    = true;
            n.ReadAt    = now;
            n.UpdatedAt = now;
        }

        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int notificationId, int userId)
    {
        var db           = (DbContext)_dbAccessor.GetDbContext();
        var notification = await db.Set<Notification>()
            .FirstOrDefaultAsync(n =>
                n.Id == notificationId &&
                !n.IsDeleted           &&
                (n.UserId == userId || n.UserId == null));

        if (notification == null) return false;

        notification.IsDeleted = true;
        notification.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return true;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<Notification> PersistAsync(
        int?    userId,
        string  title,
        string  message,
        string  type,
        string? actionUrl,
        string? icon)
    {
        var db = (DbContext)_dbAccessor.GetDbContext();

        var entity = new Notification
        {
            UserId           = userId,
            Title            = title,
            Message          = message,
            NotificationType = type,
            ActionUrl        = actionUrl,
            Icon             = icon,
            IsRead           = false,
            IsDeleted        = false,
            CreatedAt        = DateTime.UtcNow
        };

        db.Set<Notification>().Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    private static NotificationDto MapToDto(Notification n) => new()
    {
        Id               = n.Id,
        Title            = n.Title,
        Message          = n.Message,
        NotificationType = n.NotificationType,
        ActionUrl        = n.ActionUrl,
        Icon             = n.Icon,
        IsRead           = n.IsRead,
        ReadAt           = n.ReadAt,
        CreatedAt        = n.CreatedAt
    };
}
