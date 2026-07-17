namespace Uyteck.Application.DTOs.PurchaseOrder;

public class PurchaseOrderDto
{
    public int      Id                    { get; set; }
    public string   PurchaseOrderNumber   { get; set; } = null!;
    public int      SupplierId            { get; set; }
    public string?  SupplierName          { get; set; }
    public int      BranchId              { get; set; }
    public string?  BranchName            { get; set; }
    public string   Status                { get; set; } = null!;
    public DateTime OrderDate             { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public decimal  TotalAmount           { get; set; }
    public string   PaymentStatus         { get; set; } = null!;
    public decimal  PaidAmount            { get; set; }
    public decimal  DueAmount             => TotalAmount - PaidAmount;
    public string?  Notes                 { get; set; }
    public List<PurchaseOrderItemDto> Items { get; set; } = new();
    public DateTime? CreatedAt            { get; set; }
    public DateTime? UpdatedAt            { get; set; }
}

public class PurchaseOrderItemDto
{
    public int     Id               { get; set; }
    public int     RawMaterialId    { get; set; }
    public string? RawMaterialName  { get; set; }
    public string? Unit             { get; set; }
    public decimal QuantityOrdered  { get; set; }
    public decimal QuantityReceived { get; set; }
    public decimal UnitCost         { get; set; }
    public decimal LineTotal        { get; set; }
}

public class PurchaseOrderItemInputDto
{
    public int     RawMaterialId   { get; set; }
    public decimal QuantityOrdered { get; set; }
    public decimal UnitCost        { get; set; }
}

public class CreatePurchaseOrderDto
{
    public int      SupplierId            { get; set; }
    public int      BranchId              { get; set; }
    public DateTime OrderDate             { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public string?  Notes                 { get; set; }
    public List<PurchaseOrderItemInputDto> Items { get; set; } = new();
}

public class PurchaseOrderFilterDto
{
    public string? Search     { get; set; }
    public int?    BranchId   { get; set; }
    public int?    SupplierId { get; set; }
    public string? Status     { get; set; }
    public string? SortField  { get; set; }
    public int     SortOrder  { get; set; } = 1;
    public int     Page       { get; set; } = 1;
    public int     PageSize   { get; set; } = 10;
}

/// <summary>One line of a goods-receive request.</summary>
public class ReceiveGoodsItemDto
{
    public int      PurchaseOrderItemId { get; set; }
    public decimal  QuantityReceived    { get; set; }
    public DateTime? ExpiryDate         { get; set; }
}

public class ReceiveGoodsDto
{
    public List<ReceiveGoodsItemDto> Items { get; set; } = new();
}

public class RecordPurchasePaymentDto
{
    public decimal Amount { get; set; }
}
