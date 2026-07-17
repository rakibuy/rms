namespace Uyteck.Application.DTOs.Order;

public class OrderDto
{
    public int      Id                  { get; set; }
    public string   OrderNumber         { get; set; } = null!;
    public int      BranchId            { get; set; }
    public string?  BranchName          { get; set; }
    public int?     TableId             { get; set; }
    public string?  TableNumber         { get; set; }
    public int?     CustomerId          { get; set; }
    public string?  CustomerDisplayName { get; set; }
    public string   OrderType           { get; set; } = null!;
    public string   Status              { get; set; } = null!;
    public string?  CustomerName        { get; set; }
    public string?  CustomerPhone       { get; set; }
    public string?  DeliveryAddress     { get; set; }
    public decimal  SubTotal            { get; set; }
    public decimal  DiscountAmount      { get; set; }
    public string?  DiscountType        { get; set; }
    public string?  CouponCode          { get; set; }
    public decimal  ServiceChargeAmount { get; set; }
    public decimal  TaxAmount           { get; set; }
    public decimal  VatAmount           { get; set; }
    public decimal  TipAmount           { get; set; }
    public decimal  RoundOffAmount      { get; set; }
    public decimal  TotalAmount         { get; set; }
    public string?  PaymentMethod       { get; set; }
    public string   PaymentStatus       { get; set; } = null!;
    public string?  Notes               { get; set; }
    public int?     CreatedByUserId     { get; set; }
    public string?  CreatedByUserName   { get; set; }
    public DateTime? CreatedAt          { get; set; }
    public DateTime? UpdatedAt          { get; set; }

    /// <summary>Set only when CheckoutAsync routed PaymentMethod through a real payment gateway
    /// (BKASH/SSLCOMMERZ/STRIPE/PAYPAL) — the caller (POS/public order page) should redirect the
    /// customer's browser here instead of treating the order as already paid.</summary>
    public string? PaymentRedirectUrl { get; set; }

    /// <summary>The gateway's own session/paymentID reference for this pending payment attempt.</summary>
    public string? PaymentGatewayReference { get; set; }

    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int      Id                    { get; set; }
    public int      OrderId               { get; set; }
    public int      MenuItemId            { get; set; }
    public int?     MenuItemVariantId     { get; set; }
    public string?  MenuItemVariantName   { get; set; }
    public string   MenuItemNameSnapshot  { get; set; } = null!;
    public int      Quantity              { get; set; }
    public decimal  UnitPrice             { get; set; }
    public decimal  LineTotal             { get; set; }
    public string?  Notes                 { get; set; }
    public string   KitchenStatus         { get; set; } = null!;
    public string   Priority              { get; set; } = null!;
    public int?     PreparationTimeMinutes{ get; set; }
    public DateTime? CreatedAt            { get; set; }
    public DateTime? UpdatedAt            { get; set; }

    public List<OrderItemAddonDto> Addons { get; set; } = new();
}

public class OrderItemAddonDto
{
    public int     Id                 { get; set; }
    public int     OrderItemId        { get; set; }
    public int     AddonId            { get; set; }
    public string  AddonNameSnapshot  { get; set; } = null!;
    public decimal ExtraPriceSnapshot { get; set; }
}

// ─── Create / update inputs ────────────────────────────────────────────────

/// <summary>Client only sends identifiers + quantity/notes — money fields are always recomputed server-side.</summary>
public class OrderItemInputDto
{
    public int       MenuItemId        { get; set; }
    public int?      MenuItemVariantId { get; set; }
    public int       Quantity          { get; set; } = 1;
    public string?   Notes             { get; set; }
    public string    Priority          { get; set; } = "NORMAL";
    public List<int> AddonIds          { get; set; } = new();
}

/// <summary>Used to create a draft order (Hold) — an order with Status=DRAFT and its items.</summary>
public class CreateOrderDto
{
    public int     BranchId        { get; set; }
    public int?    TableId         { get; set; }
    public string  OrderType       { get; set; } = "DINE_IN";
    /// <summary>Set when this order belongs to a registered customer — CustomerName/CustomerPhone are then
    /// auto-filled server-side from the Customer record for display/receipt convenience.</summary>
    public int?    CustomerId      { get; set; }
    public string? CustomerName    { get; set; }
    public string? CustomerPhone   { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? Notes           { get; set; }

    public decimal  DiscountAmount      { get; set; } = 0;
    public string?  DiscountType        { get; set; }
    public string?  CouponCode          { get; set; }
    public decimal  ServiceChargeAmount { get; set; } = 0;
    public decimal  TaxAmount           { get; set; } = 0;
    public decimal  VatAmount           { get; set; } = 0;
    public decimal  TipAmount           { get; set; } = 0;
    public decimal  RoundOffAmount      { get; set; } = 0;

    public List<OrderItemInputDto> Items { get; set; } = new();
}

/// <summary>Used to update/resume a still-DRAFT order — replaces items and charge fields.</summary>
public class UpdateOrderDto : CreateOrderDto
{
}

public class OrderFilterDto
{
    public string? Search        { get; set; }
    public int?    BranchId      { get; set; }
    public string? Status        { get; set; }
    public string? PaymentStatus { get; set; }
    public string? OrderType     { get; set; }
    public string? SortField     { get; set; }
    public int     SortOrder     { get; set; } = 1;
    public int     Page          { get; set; } = 1;
    public int     PageSize      { get; set; } = 10;
}

public class UpdateOrderStatusDto
{
    public string Status { get; set; } = null!;
}

public class UpdateKitchenItemStatusDto
{
    public string Status { get; set; } = null!;
}

public class CheckoutDto
{
    public string  PaymentMethod   { get; set; } = null!;
    public decimal? AmountTendered { get; set; }
}

public class SplitBillDto
{
    public List<int> OrderItemIds { get; set; } = new();
}

public class MergeBillDto
{
    public int SecondaryOrderId { get; set; }
}

public class SendReceiptDto
{
    /// <summary>"email" | "sms" | "whatsapp".</summary>
    public string  Channel     { get; set; } = null!;
    public string? Destination { get; set; }
}
