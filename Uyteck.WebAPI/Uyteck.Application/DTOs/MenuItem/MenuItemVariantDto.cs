namespace Uyteck.Application.DTOs.MenuItem;

public class MenuItemVariantDto
{
    public int     Id           { get; set; }
    public int     MenuItemId   { get; set; }
    public string  Name         { get; set; } = null!;
    public decimal Price        { get; set; }
    public bool    IsDefault    { get; set; }
    public int     DisplayOrder { get; set; }
}

/// <summary>Used for both create and update — variants are replaced wholesale on update.</summary>
public class MenuItemVariantInputDto
{
    public string  Name         { get; set; } = null!;
    public decimal Price        { get; set; }
    public bool    IsDefault    { get; set; } = false;
    public int     DisplayOrder { get; set; } = 0;
}
