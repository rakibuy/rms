namespace Uyteck.Application.DTOs.MenuItem;

public class MenuItemDto
{
    public int      Id           { get; set; }
    public int      CategoryId   { get; set; }
    public string?  CategoryName { get; set; }
    public string   Name         { get; set; } = null!;
    public string?  Description  { get; set; }
    public string?  ImageUrl     { get; set; }
    public string?  Sku          { get; set; }
    public decimal  Price        { get; set; }
    public decimal  CostPrice    { get; set; }
    public decimal  TaxPercent   { get; set; }
    public decimal  VatPercent   { get; set; }
    public string   Availability { get; set; } = null!;
    public int?     BranchId     { get; set; }
    public string?  BranchName   { get; set; }
    public bool     IsActive     { get; set; }
    public DateTime? CreatedAt   { get; set; }
    public DateTime? UpdatedAt   { get; set; }

    public List<MenuItemVariantDto> Variants { get; set; } = new();

    /// <summary>Assigned addon ids.</summary>
    public List<int> Addons { get; set; } = new();
}

public class CreateMenuItemDto
{
    public int      CategoryId   { get; set; }
    public string   Name         { get; set; } = null!;
    public string?  Description  { get; set; }
    public string?  ImageUrl     { get; set; }
    public string?  Sku          { get; set; }
    public decimal  Price        { get; set; }
    public decimal  CostPrice    { get; set; }
    public decimal  TaxPercent   { get; set; } = 0;
    public decimal  VatPercent   { get; set; } = 0;
    public string   Availability { get; set; } = "AVAILABLE";
    public int?     BranchId     { get; set; }
    public bool     IsActive     { get; set; } = true;

    public List<MenuItemVariantInputDto> Variants { get; set; } = new();

    /// <summary>Addon ids to assign to this item.</summary>
    public List<int> AddonIds { get; set; } = new();
}

public class MenuItemFilterDto
{
    public string? Search     { get; set; }
    public int?    CategoryId { get; set; }
    public int?    BranchId   { get; set; }
    public string? SortField  { get; set; }
    public int     SortOrder  { get; set; } = 1;
    public int     Page       { get; set; } = 1;
    public int     PageSize   { get; set; } = 10;
}

/// <summary>Lightweight query for the POS item grid — name/SKU search + availability filter, no paging ceremony.</summary>
public class PosMenuItemQueryDto
{
    public string? Search     { get; set; }
    public int?    CategoryId { get; set; }
    public int?    BranchId   { get; set; }
}
