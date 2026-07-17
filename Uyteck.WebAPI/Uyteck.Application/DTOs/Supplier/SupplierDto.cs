namespace Uyteck.Application.DTOs.Supplier;

public class SupplierDto
{
    public int      Id            { get; set; }
    public string   CompanyName   { get; set; } = null!;
    public string?  ContactPerson { get; set; }
    public string?  Phone         { get; set; }
    public string?  Email         { get; set; }
    public string?  Address       { get; set; }
    public bool     IsActive      { get; set; }
    public DateTime? CreatedAt    { get; set; }
    public DateTime? UpdatedAt    { get; set; }
}

public class CreateSupplierDto
{
    public string  CompanyName   { get; set; } = null!;
    public string? ContactPerson { get; set; }
    public string? Phone         { get; set; }
    public string? Email         { get; set; }
    public string? Address       { get; set; }
    public bool    IsActive      { get; set; } = true;
}

public class SupplierFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class SupplierDueDto
{
    public int     SupplierId  { get; set; }
    public string  CompanyName { get; set; } = null!;
    public decimal TotalDue    { get; set; }
}

public class SupplierPurchaseHistoryItemDto
{
    public int      PurchaseOrderId     { get; set; }
    public string   PurchaseOrderNumber { get; set; } = null!;
    public string   Status              { get; set; } = null!;
    public string   PaymentStatus       { get; set; } = null!;
    public decimal  TotalAmount         { get; set; }
    public decimal  PaidAmount          { get; set; }
    public DateTime OrderDate           { get; set; }
}
