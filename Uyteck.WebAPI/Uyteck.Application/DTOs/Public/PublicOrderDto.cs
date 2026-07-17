namespace Uyteck.Application.DTOs.Public;

/// <summary>Public/anonymous order placement input — mirrors CreateOrderDto but deliberately narrower:
/// no manual discounts, no POS-only fields, OrderType restricted to DINE_IN|TAKEAWAY (validated in the
/// controller/service — DELIVERY is out of scope for an unauthenticated QR/self-order flow).</summary>
public class PlacePublicOrderDto
{
    public int     BranchId      { get; set; }
    public int?    TableId       { get; set; }
    /// <summary>DINE_IN or TAKEAWAY only.</summary>
    public string  OrderType     { get; set; } = "DINE_IN";
    public string? CustomerName  { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CouponCode    { get; set; }
    public List<PublicOrderItemInputDto> Items { get; set; } = new();
}

public class PublicOrderItemInputDto
{
    public int       MenuItemId        { get; set; }
    public int?      MenuItemVariantId { get; set; }
    public int       Quantity          { get; set; } = 1;
    public List<int> AddonIds          { get; set; } = new();
    public string?   Notes             { get; set; }
}

/// <summary>Returned right after a public order is placed so the frontend can show a confirmation screen.</summary>
public class PublicOrderConfirmationDto
{
    public int     Id          { get; set; }
    public string  OrderNumber { get; set; } = null!;
    public string  Status      { get; set; } = null!;
    public decimal TotalAmount { get; set; }
}

/// <summary>Minimal, non-sensitive status snapshot for a customer polling their own just-placed order.
/// Deliberately excludes customer contact info / branch internals / other customers' data.</summary>
public class PublicOrderStatusDto
{
    public int     Id          { get; set; }
    public string  OrderNumber { get; set; } = null!;
    public string  Status      { get; set; } = null!;
    public string  PaymentStatus { get; set; } = null!;
    public decimal TotalAmount { get; set; }
    public List<PublicOrderStatusItemDto> Items { get; set; } = new();
}

public class PublicOrderStatusItemDto
{
    public string Name          { get; set; } = null!;
    public int    Quantity      { get; set; }
    public string KitchenStatus { get; set; } = null!;
}

/// <summary>Input for POST /api/public/orders/{id}/pay — the public /pay/:orderId page (Phase 13).
/// Gateway must be one of BKASH/SSLCOMMERZ/STRIPE/PAYPAL.</summary>
public class PublicInitiatePaymentDto
{
    public string Gateway { get; set; } = null!;
}

/// <summary>Result of POST /api/public/orders/{id}/pay — the pay page redirects the customer's browser
/// to RedirectUrl.</summary>
public class PublicInitiatePaymentResultDto
{
    public bool    Success     { get; set; }
    public string? RedirectUrl { get; set; }
    public string? Message     { get; set; }
}
