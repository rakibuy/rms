using Microsoft.AspNetCore.SignalR;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Hubs;

namespace Uyteck.WebAPI.Services;

/// <summary>
/// Concrete implementation of INotificationPusher that uses ASP.NET Core SignalR.
/// Lives in the WebAPI layer so it can reference NotificationHub without creating
/// a circular project dependency.
/// Registered as Singleton (IHubContext is Singleton-safe).
/// </summary>
public class SignalRNotificationPusher : INotificationPusher
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationPusher(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task PushToUserAsync(int userId, NotificationDto notification)
        => _hubContext.Clients
                      .Group($"user_{userId}")
                      .SendAsync("ReceiveNotification", notification);

    public Task PushToAllAsync(NotificationDto notification)
        => _hubContext.Clients.All.SendAsync("ReceiveNotification", notification);
}
