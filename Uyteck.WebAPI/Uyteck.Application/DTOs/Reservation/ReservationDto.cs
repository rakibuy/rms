namespace Uyteck.Application.DTOs.Reservation;

public class ReservationDto
{
    public int       Id                  { get; set; }
    public string    CustomerName        { get; set; } = null!;
    public string    Phone               { get; set; } = null!;
    public DateTime  ReservationDateTime { get; set; }
    public int       Guests              { get; set; }
    public string?   Notes               { get; set; }
    public string    Status              { get; set; } = null!;
    public int?      TableId             { get; set; }
    public string?   TableNumber         { get; set; }
    public int       BranchId            { get; set; }
    public string?   BranchName          { get; set; }
    public DateTime? CreatedAt           { get; set; }
    public DateTime? UpdatedAt           { get; set; }
}

public class CreateReservationDto
{
    public string    CustomerName        { get; set; } = null!;
    public string    Phone               { get; set; } = null!;
    public DateTime  ReservationDateTime { get; set; }
    public int       Guests              { get; set; }
    public string?   Notes               { get; set; }
    public string    Status              { get; set; } = "PENDING";
    public int?      TableId             { get; set; }
    public int       BranchId            { get; set; }
}

public class ReservationFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? Status    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class UpdateReservationStatusDto
{
    public string Status { get; set; } = null!;
}
