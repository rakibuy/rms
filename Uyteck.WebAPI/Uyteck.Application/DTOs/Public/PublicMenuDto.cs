namespace Uyteck.Application.DTOs.Public;

/// <summary>Read-only, public-facing shape for the digital menu (QR "Scan &amp; Order" flow).
/// Deliberately excludes cost price / SKU / internal-only fields present on the admin MenuItemDto.</summary>
public class PublicMenuDto
{
    public int                     BranchId       { get; set; }
    public string                  RestaurantName { get; set; } = null!;
    public string?                 LogoUrl        { get; set; }
    public string?                 Address        { get; set; }
    public string?                 Phone          { get; set; }
    public string?                 Currency       { get; set; }
    public List<PublicMenuCategoryDto> Categories { get; set; } = new();
}

public class PublicMenuCategoryDto
{
    public int    Id           { get; set; }
    public string Name         { get; set; } = null!;
    public string? Description { get; set; }
    public int    DisplayOrder { get; set; }
    public List<PublicMenuItemDto> Items { get; set; } = new();
}

public class PublicMenuItemDto
{
    public int     Id          { get; set; }
    public string  Name        { get; set; } = null!;
    public string? Description { get; set; }
    public string? ImageUrl    { get; set; }
    public decimal Price       { get; set; }

    public List<PublicMenuItemVariantDto> Variants { get; set; } = new();
    public List<PublicMenuAddonDto>       Addons   { get; set; } = new();
}

public class PublicMenuItemVariantDto
{
    public int     Id        { get; set; }
    public string  Name      { get; set; } = null!;
    public decimal Price     { get; set; }
    public bool    IsDefault { get; set; }
}

public class PublicMenuAddonDto
{
    public int     Id         { get; set; }
    public string  Name       { get; set; } = null!;
    public decimal ExtraPrice { get; set; }
}

/// <summary>Resolves a scanned table QR code to its branch/table-number so the frontend can confirm
/// "You're ordering for Table 5" before showing the menu.</summary>
public class PublicTableInfoDto
{
    public int    TableId     { get; set; }
    public int    BranchId    { get; set; }
    public string BranchName  { get; set; } = null!;
    public string TableNumber { get; set; } = null!;
    public string Status      { get; set; } = null!;
}

/// <summary>Minimal, public-safe branch shape for a "choose your location" step on a customer-facing
/// site — deliberately excludes manager/internal fields present on the admin BranchDto.</summary>
public class PublicBranchDto
{
    public int     Id      { get; set; }
    public string  Name    { get; set; } = null!;
    public string? Address { get; set; }
    public string? Phone   { get; set; }
}
