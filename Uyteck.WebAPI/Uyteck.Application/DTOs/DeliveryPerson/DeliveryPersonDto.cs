namespace Uyteck.Application.DTOs.DeliveryPerson;

public class DeliveryPersonDto
{
    public int      Id            { get; set; }
    public string   Name          { get; set; } = null!;
    public string   Phone         { get; set; } = null!;
    public string?  Email         { get; set; }
    public string?  VehicleInfo   { get; set; }
    public int?     UserId        { get; set; }
    public string   CurrentStatus { get; set; } = null!;
    public int      BranchId      { get; set; }
    public string?  BranchName    { get; set; }
    public bool     IsActive      { get; set; }
    public DateTime? CreatedAt    { get; set; }
    public DateTime? UpdatedAt    { get; set; }
}

public class CreateDeliveryPersonDto
{
    public string  Name        { get; set; } = null!;
    public string  Phone       { get; set; } = null!;
    public string? Email       { get; set; }
    public string? VehicleInfo { get; set; }
    public int?    UserId      { get; set; }
    public int     BranchId    { get; set; }
    public bool    IsActive    { get; set; } = true;
}

public class DeliveryPersonFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
