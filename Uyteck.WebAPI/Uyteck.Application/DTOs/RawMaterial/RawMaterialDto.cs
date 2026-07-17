namespace Uyteck.Application.DTOs.RawMaterial;

public class RawMaterialDto
{
    public int      Id            { get; set; }
    public string   Name          { get; set; } = null!;
    public string   Unit          { get; set; } = null!;
    public decimal  CurrentStock  { get; set; }
    public decimal  ReorderLevel  { get; set; }
    public decimal  CostPerUnit   { get; set; }
    public int      BranchId      { get; set; }
    public string?  BranchName    { get; set; }
    public bool     IsLowStock    { get; set; }
    public bool     IsActive      { get; set; }
    public DateTime? CreatedAt    { get; set; }
    public DateTime? UpdatedAt    { get; set; }
}

public class CreateRawMaterialDto
{
    public string  Name         { get; set; } = null!;
    public string  Unit         { get; set; } = null!;
    public decimal ReorderLevel { get; set; } = 0;
    public int     BranchId     { get; set; }
    public bool    IsActive     { get; set; } = true;
}

public class RawMaterialFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

/// <summary>Manual stock correction — writes an ADJUSTMENT StockMovement.</summary>
public class StockAdjustmentDto
{
    public decimal Quantity   { get; set; }
    public bool    IsIncrease { get; set; }
    public string? Notes      { get; set; }
}

public class ExpiringBatchDto
{
    public int      RawMaterialId   { get; set; }
    public string   RawMaterialName { get; set; } = null!;
    public decimal  Quantity        { get; set; }
    public DateTime ExpiryDate      { get; set; }
    public DateTime? PurchasedAt    { get; set; }
}
