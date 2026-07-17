namespace Uyteck.Application.DTOs.Delivery;

public class DeliveryDto
{
    public int      Id                       { get; set; }
    public int      OrderId                  { get; set; }
    public string?  OrderNumber              { get; set; }
    public int?     DeliveryPersonId         { get; set; }
    public string?  DeliveryPersonName       { get; set; }
    public string?  DeliveryPersonPhone      { get; set; }
    public string   Status                   { get; set; } = null!;
    public string   DeliveryAddress          { get; set; } = null!;
    public decimal? Latitude                 { get; set; }
    public decimal? Longitude                { get; set; }
    public DateTime? LastLocationUpdatedAt   { get; set; }
    public decimal  DeliveryCharge           { get; set; }
    public string?  ProofOfDeliveryImageUrl  { get; set; }
    public string?  ProofOfDeliveryNotes     { get; set; }
    public string?  FailureReason            { get; set; }
    public DateTime? AssignedAt              { get; set; }
    public DateTime? PickedUpAt              { get; set; }
    public DateTime? DeliveredAt             { get; set; }
    public DateTime? CreatedAt               { get; set; }
    public DateTime? UpdatedAt               { get; set; }
}

public class DeliveryFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? Status    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class AssignDeliveryDto
{
    public int DeliveryPersonId { get; set; }
}

public class UpdateDeliveryLocationDto
{
    public decimal Latitude  { get; set; }
    public decimal Longitude { get; set; }
}

public class MarkDeliveredDto
{
    public string? ProofOfDeliveryImageUrl { get; set; }
    public string? ProofOfDeliveryNotes    { get; set; }
}

public class MarkFailedDto
{
    public string FailureReason { get; set; } = null!;
}
