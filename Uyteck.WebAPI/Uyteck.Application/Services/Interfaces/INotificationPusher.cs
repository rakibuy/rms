using Uyteck.Application.DTOs.Notification;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Abstraction for real-time notification delivery.
/// The Application layer depends on this interface; the WebAPI layer
/// provides the concrete implementation (SignalR, WebSocket, etc.)
/// without creating a circular project reference.
/// </summary>
public interface INotificationPusher
{
    /// <summary>Push a notification to a specific user (by userId group).</summary>
    Task PushToUserAsync(int userId, NotificationDto notification);

    /// <summary>Push a notification to all connected clients.</summary>
    Task PushToAllAsync(NotificationDto notification);
}
