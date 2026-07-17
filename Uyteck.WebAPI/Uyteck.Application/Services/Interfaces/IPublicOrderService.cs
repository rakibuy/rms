using Uyteck.Application.DTOs.Public;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>Backs the unauthenticated, rate-limited PublicOrderController. This is the single
/// channel-agnostic "place an order" mechanism for any unauthenticated client (QR scan today; the same
/// API would serve a future mobile app / WhatsApp bot / Facebook or Google ordering integration — no
/// separate per-channel stub controllers are needed).</summary>
public interface IPublicOrderService
{
    /// <summary>Validates input, creates the order as a DRAFT via IOrderService with userId: null, then
    /// immediately sends it to the kitchen (a public order has no cashier reviewing/holding it).</summary>
    Task<PublicOrderConfirmationDto> PlaceOrderAsync(PlacePublicOrderDto dto);

    /// <summary>Minimal status snapshot for a customer polling their own just-placed order by id.</summary>
    Task<PublicOrderStatusDto?> GetStatusAsync(int orderId);
}
