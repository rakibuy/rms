namespace Uyteck.Application.DTOs.Addon;

public class AddonDto
{
    public int      Id         { get; set; }
    public string   Name       { get; set; } = null!;
    public decimal  ExtraPrice { get; set; }
    public bool     IsActive   { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateAddonDto
{
    public string  Name       { get; set; } = null!;
    public decimal ExtraPrice { get; set; }
    public bool    IsActive   { get; set; } = true;
}

public class AddonFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
