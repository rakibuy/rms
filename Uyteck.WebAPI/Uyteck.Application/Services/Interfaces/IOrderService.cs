using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Order;

namespace Uyteck.Application.Services.Interfaces;

public interface IOrderService
{
    Task<OrderDto?> GetByIdAsync(int id);
    Task<PagedResult<OrderDto>> GetPagedAsync(OrderFilterDto filter);

    /// <summary>Create a new order as DRAFT ("Hold"). Item prices/addons are recomputed server-side.
    /// userId is null for public/anonymous orders (QR "Scan &amp; Order" flow) — authenticated callers
    /// (POS) continue to pass the real user id from the JWT.</summary>
    Task<OrderDto> CreateDraftAsync(CreateOrderDto dto, int? userId);

    /// <summary>Replace items/charges on a still-DRAFT order ("Resume Order").</summary>
    Task<OrderDto> UpdateDraftAsync(int orderId, UpdateOrderDto dto);

    /// <summary>DRAFT → PENDING. This is the point the order becomes visible on the KDS board.</summary>
    Task<OrderDto> SendToKitchenAsync(int orderId);

    /// <summary>Advances a single order item's kitchen status. Auto-bumps Order.Status to READY when all items are READY.</summary>
    Task<OrderDto> UpdateOrderItemKitchenStatusAsync(int orderId, int orderItemId, string status);

    /// <summary>General order-level status transition (e.g. READY → DELIVERED, or → CANCELLED).</summary>
    Task<OrderDto> UpdateOrderStatusAsync(int orderId, string status);

    /// <summary>Records payment method + marks paid; nudges status toward DELIVERED for takeaway/dine-in-paid-at-counter flows.
    /// For a gateway PaymentMethod (BKASH/SSLCOMMERZ/STRIPE/PAYPAL) this instead initiates the payment and
    /// returns a redirect URL (OrderDto.PaymentRedirectUrl) without marking the order PAID yet.</summary>
    Task<OrderDto> CheckoutAsync(int orderId, CheckoutDto dto);

    /// <summary>Finalizes a gateway payment once PaymentCallbackController confirms it succeeded via
    /// IPaymentGatewayService.VerifyPaymentAsync — applies the same PAID finalization CASH/CARD/WALLET
    /// checkout applies immediately (coupon redemption, loyalty, table release, receipt). Idempotent.</summary>
    Task<OrderDto> MarkGatewayPaymentPaidAsync(int orderId);

    /// <summary>All order items across active orders for a branch, shaped as a kanban board (New/Accepted/Cooking/Ready).</summary>
    Task<KitchenQueueDto> GetKitchenQueueAsync(int branchId);

    Task<bool> DeleteAsync(int id);

    /// <summary>Moves the given items off an existing order into a brand-new order (same table/branch/type). Recalculates both.</summary>
    Task<OrderDto> SplitBillAsync(int orderId, SplitBillDto dto);

    /// <summary>Moves all items from the secondary order into the primary order, cancels the secondary, recalculates the primary.</summary>
    Task<OrderDto> MergeBillAsync(int primaryOrderId, MergeBillDto dto);

    Task<byte[]> GenerateReceiptPdfAsync(int orderId);

    Task SendReceiptAsync(int orderId, SendReceiptDto dto);
}
