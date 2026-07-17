using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Delivery;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class DeliveryService : IDeliveryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly INotificationPusher _notificationPusher;
    private readonly ILogger<DeliveryService> _logger;

    public DeliveryService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        INotificationPusher notificationPusher,
        ILogger<DeliveryService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _notificationPusher = notificationPusher;
        _logger = logger;
    }

    public async Task<DeliveryDto?> GetByIdAsync(int id)
    {
        var delivery = await _unitOfWork.Deliveries.GetByIdWithDetailsAsync(id);
        return delivery == null ? null : _mapper.Map<DeliveryDto>(delivery);
    }

    public async Task<PagedResult<DeliveryDto>> GetPagedAsync(DeliveryFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Deliveries.GetPagedAsync(
            filter.Search, filter.BranchId, filter.Status, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<DeliveryDto>
        {
            Items = _mapper.Map<List<DeliveryDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<Delivery> CreateForOrderAsync(Order order)
    {
        var charge = await GetDeliverySettingDecimalAsync("Delivery:FlatCharge", 50m);

        var delivery = new Delivery
        {
            OrderId         = order.Id,
            Status          = DeliveryStatus.PENDING.ToString(),
            DeliveryAddress = order.DeliveryAddress ?? string.Empty,
            DeliveryCharge  = charge,
            CreatedAt       = DateTime.UtcNow,
            UpdatedAt       = DateTime.UtcNow
        };

        var db = _dbContextAccessor.GetDbContext();
        db.Set<Delivery>().Add(delivery);
        await db.SaveChangesAsync();

        _logger.LogInformation("Delivery created for order {OrderId} (delivery {DeliveryId})", order.Id, delivery.Id);

        return delivery;
    }

    public async Task<DeliveryDto> AssignAsync(int deliveryId, int deliveryPersonId)
    {
        var delivery = await _unitOfWork.Deliveries.GetByIdAsync(deliveryId);
        if (delivery == null)
        {
            throw new KeyNotFoundException($"Delivery with ID {deliveryId} not found");
        }

        var deliveryPerson = await _unitOfWork.DeliveryPersons.GetByIdAsync(deliveryPersonId);
        if (deliveryPerson == null)
        {
            throw new InvalidOperationException("Selected delivery person was not found");
        }

        if (delivery.Status is nameof(DeliveryStatus.DELIVERED) or nameof(DeliveryStatus.FAILED))
        {
            throw new InvalidOperationException($"Cannot assign a delivery that is already {delivery.Status}");
        }

        delivery.DeliveryPersonId = deliveryPersonId;
        delivery.Status          = DeliveryStatus.ASSIGNED.ToString();
        delivery.AssignedAt      = DateTime.UtcNow;
        delivery.UpdatedAt       = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);

        deliveryPerson.CurrentStatus = DeliveryPersonStatus.ON_DELIVERY.ToString();
        deliveryPerson.UpdatedAt     = DateTime.UtcNow;
        await _unitOfWork.DeliveryPersons.UpdateAsync(deliveryPerson);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} assigned to delivery person {DeliveryPersonId}", deliveryId, deliveryPersonId);

        await PushDeliveryUpdatedAsync(delivery.Id, "DeliveryAssigned");

        return await LoadDtoAsync(deliveryId);
    }

    public async Task<DeliveryDto> MarkPickedUpAsync(int deliveryId)
    {
        var delivery = await GetRequiredAsync(deliveryId);

        delivery.Status     = DeliveryStatus.PICKED_UP.ToString();
        delivery.PickedUpAt = DateTime.UtcNow;
        delivery.UpdatedAt  = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} marked picked up", deliveryId);

        await PushDeliveryUpdatedAsync(deliveryId, "DeliveryPickedUp");

        return await LoadDtoAsync(deliveryId);
    }

    public async Task<DeliveryDto> MarkOnTheWayAsync(int deliveryId)
    {
        var delivery = await GetRequiredAsync(deliveryId);

        delivery.Status    = DeliveryStatus.ON_THE_WAY.ToString();
        delivery.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} marked on the way", deliveryId);

        await PushDeliveryUpdatedAsync(deliveryId, "DeliveryOnTheWay");

        return await LoadDtoAsync(deliveryId);
    }

    public async Task<DeliveryDto> UpdateLocationAsync(int deliveryId, decimal latitude, decimal longitude)
    {
        var delivery = await GetRequiredAsync(deliveryId);

        delivery.Latitude              = latitude;
        delivery.Longitude             = longitude;
        delivery.LastLocationUpdatedAt = DateTime.UtcNow;
        delivery.UpdatedAt             = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} location updated", deliveryId);

        await PushDeliveryUpdatedAsync(deliveryId, "DeliveryLocationUpdated");

        return await LoadDtoAsync(deliveryId);
    }

    public async Task<DeliveryDto> MarkDeliveredAsync(int deliveryId, string? proofImageUrl, string? notes)
    {
        var delivery = await GetRequiredAsync(deliveryId);

        delivery.Status                  = DeliveryStatus.DELIVERED.ToString();
        delivery.DeliveredAt              = DateTime.UtcNow;
        delivery.ProofOfDeliveryImageUrl  = proofImageUrl;
        delivery.ProofOfDeliveryNotes     = notes;
        delivery.UpdatedAt                = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);

        if (delivery.DeliveryPersonId.HasValue)
        {
            var deliveryPerson = await _unitOfWork.DeliveryPersons.GetByIdAsync(delivery.DeliveryPersonId.Value);
            if (deliveryPerson != null)
            {
                deliveryPerson.CurrentStatus = DeliveryPersonStatus.AVAILABLE.ToString();
                deliveryPerson.UpdatedAt     = DateTime.UtcNow;
                await _unitOfWork.DeliveryPersons.UpdateAsync(deliveryPerson);
            }
        }

        // Bump the linked order forward to DELIVERED if it isn't already — mirrors the minimal
        // status-set logic in OrderService.UpdateOrderStatusAsync rather than calling into OrderService
        // directly, avoiding a circular dependency between the two services.
        var db = _dbContextAccessor.GetDbContext();
        var order = await db.Set<Order>().FirstOrDefaultAsync(o => o.Id == delivery.OrderId);
        if (order != null && order.Status != OrderStatus.DELIVERED.ToString())
        {
            order.Status    = OrderStatus.DELIVERED.ToString();
            order.UpdatedAt = DateTime.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} marked delivered", deliveryId);

        await PushDeliveryUpdatedAsync(deliveryId, "DeliveryDelivered");

        return await LoadDtoAsync(deliveryId);
    }

    public async Task<DeliveryDto> MarkFailedAsync(int deliveryId, string reason)
    {
        var delivery = await GetRequiredAsync(deliveryId);

        delivery.Status        = DeliveryStatus.FAILED.ToString();
        delivery.FailureReason = reason;
        delivery.UpdatedAt     = DateTime.UtcNow;
        await _unitOfWork.Deliveries.UpdateAsync(delivery);

        if (delivery.DeliveryPersonId.HasValue)
        {
            var deliveryPerson = await _unitOfWork.DeliveryPersons.GetByIdAsync(delivery.DeliveryPersonId.Value);
            if (deliveryPerson != null)
            {
                deliveryPerson.CurrentStatus = DeliveryPersonStatus.AVAILABLE.ToString();
                deliveryPerson.UpdatedAt     = DateTime.UtcNow;
                await _unitOfWork.DeliveryPersons.UpdateAsync(deliveryPerson);
            }
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Delivery {DeliveryId} marked failed: {Reason}", deliveryId, reason);

        await PushDeliveryUpdatedAsync(deliveryId, "DeliveryFailed");

        return await LoadDtoAsync(deliveryId);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task<Delivery> GetRequiredAsync(int deliveryId)
    {
        var delivery = await _unitOfWork.Deliveries.GetByIdAsync(deliveryId);
        if (delivery == null)
        {
            throw new KeyNotFoundException($"Delivery with ID {deliveryId} not found");
        }
        return delivery;
    }

    private async Task<DeliveryDto> LoadDtoAsync(int deliveryId)
    {
        var reloaded = await _unitOfWork.Deliveries.GetByIdWithDetailsAsync(deliveryId);
        return _mapper.Map<DeliveryDto>(reloaded);
    }

    private async Task<decimal> GetDeliverySettingDecimalAsync(string key, decimal fallback)
    {
        var db = _dbContextAccessor.GetDbContext();
        var value = await db.Set<AppSetting>()
            .Where(s => s.Category == "Delivery" && s.SettingKey == key && s.IsDeleted == false)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync();

        return decimal.TryParse(value, out var parsed) ? parsed : fallback;
    }

    /// <summary>Broadcasts a lightweight delivery event so a connected admin tracking view can refresh —
    /// mirrors OrderService.PushOrderUpdatedAsync, reusing the same NotificationHub pipeline (no new hub).
    /// Best-effort: never lets a SignalR hiccup fail the underlying delivery mutation.</summary>
    private async Task PushDeliveryUpdatedAsync(int deliveryId, string eventType)
    {
        try
        {
            await _notificationPusher.PushToAllAsync(new NotificationDto
            {
                Title            = "DeliveryUpdated",
                Message          = $"{eventType}:{deliveryId}",
                NotificationType = "INFO",
                ActionUrl        = "/deliveries",
                Icon             = "pi-truck",
                IsRead           = false,
                CreatedAt        = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to push delivery update notification for delivery {DeliveryId}", deliveryId);
        }
    }
}
