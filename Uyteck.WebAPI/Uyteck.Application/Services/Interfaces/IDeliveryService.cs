using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Delivery;
using Uyteck.Core.Entities;

namespace Uyteck.Application.Services.Interfaces;

public interface IDeliveryService
{
    Task<DeliveryDto?> GetByIdAsync(int id);
    Task<PagedResult<DeliveryDto>> GetPagedAsync(DeliveryFilterDto filter);

    /// <summary>Creates the Delivery row for a DELIVERY-type order (Status=PENDING, address snapshot,
    /// charge from AppSetting). Called from OrderService.SendToKitchenAsync — never throws; the caller
    /// wraps this in a try/catch so inventory/order flow is never blocked by a delivery-setup failure.</summary>
    Task<Delivery> CreateForOrderAsync(Order order);

    /// <summary>PENDING/ASSIGNED → ASSIGNED. Sets AssignedAt and flips the delivery person to ON_DELIVERY.</summary>
    Task<DeliveryDto> AssignAsync(int deliveryId, int deliveryPersonId);

    /// <summary>ASSIGNED → PICKED_UP. Sets PickedUpAt.</summary>
    Task<DeliveryDto> MarkPickedUpAsync(int deliveryId);

    /// <summary>PICKED_UP → ON_THE_WAY.</summary>
    Task<DeliveryDto> MarkOnTheWayAsync(int deliveryId);

    /// <summary>Updates Latitude/Longitude/LastLocationUpdatedAt and broadcasts a "DeliveryLocationUpdated"
    /// event via the existing SignalR notification pipeline.</summary>
    Task<DeliveryDto> UpdateLocationAsync(int deliveryId, decimal latitude, decimal longitude);

    /// <summary>→ DELIVERED. Sets DeliveredAt, flips the delivery person back to AVAILABLE, and bumps the
    /// linked Order.Status to DELIVERED if it isn't already.</summary>
    Task<DeliveryDto> MarkDeliveredAsync(int deliveryId, string? proofImageUrl, string? notes);

    /// <summary>→ FAILED. Sets FailureReason, flips the delivery person back to AVAILABLE.</summary>
    Task<DeliveryDto> MarkFailedAsync(int deliveryId, string reason);
}
