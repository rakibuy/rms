namespace Uyteck.Application.DTOs.Notification;

/// <summary>
/// Returned by GET /api/notification and pushed via SignalR.
/// </summary>
public class NotificationDto
{
    public int     Id               { get; set; }
    public string  Title            { get; set; } = null!;
    public string  Message          { get; set; } = null!;
    public string  NotificationType { get; set; } = "INFO";
    public string? ActionUrl        { get; set; }
    public string? Icon             { get; set; }
    public bool    IsRead           { get; set; }
    public DateTime? ReadAt         { get; set; }
    public DateTime  CreatedAt      { get; set; }
}

/// <summary>
/// Paged wrapper for notifications.
/// </summary>
public class NotificationPagedResult
{
    public List<NotificationDto> Items      { get; set; } = new();
    public int                   TotalCount { get; set; }
    public int                   UnreadCount{ get; set; }
    public int                   Page       { get; set; }
    public int                   PageSize   { get; set; }
}
