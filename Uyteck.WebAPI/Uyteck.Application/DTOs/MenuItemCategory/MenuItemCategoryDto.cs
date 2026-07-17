namespace Uyteck.Application.DTOs.MenuItemCategory;

public class MenuItemCategoryDto
{
    public int      Id           { get; set; }
    public string   Name         { get; set; } = null!;
    public string?  Description  { get; set; }
    public int      DisplayOrder { get; set; }
    public bool     IsActive     { get; set; }
    public int?     BranchId     { get; set; }
    public string?  BranchName   { get; set; }
    public DateTime? CreatedAt   { get; set; }
    public DateTime? UpdatedAt   { get; set; }
}

public class CreateMenuItemCategoryDto
{
    public string  Name         { get; set; } = null!;
    public string? Description  { get; set; }
    public int     DisplayOrder { get; set; } = 0;
    public bool    IsActive     { get; set; } = true;
    public int?    BranchId     { get; set; }
}

public class MenuItemCategoryFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
