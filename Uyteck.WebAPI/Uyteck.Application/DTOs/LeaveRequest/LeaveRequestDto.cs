namespace Uyteck.Application.DTOs.LeaveRequest;

public class LeaveRequestDto
{
    public int      Id                 { get; set; }
    public int      EmployeeProfileId  { get; set; }
    public string?  EmployeeName       { get; set; }
    public string?  EmployeeCode       { get; set; }
    public string   LeaveType          { get; set; } = null!;
    public DateTime StartDate          { get; set; }
    public DateTime EndDate            { get; set; }
    public string?  Reason             { get; set; }
    public string   Status             { get; set; } = null!;
    public int?     ApprovedByUserId   { get; set; }
    public string?  ApprovedByName     { get; set; }
    public DateTime? ApprovedAt        { get; set; }
    public DateTime? CreatedAt         { get; set; }
    public DateTime? UpdatedAt         { get; set; }
}

public class CreateLeaveRequestDto
{
    public int      EmployeeProfileId { get; set; }
    public string   LeaveType         { get; set; } = null!;
    public DateTime StartDate         { get; set; }
    public DateTime EndDate           { get; set; }
    public string?  Reason            { get; set; }
}

public class LeaveRequestFilterDto
{
    public int?    EmployeeProfileId { get; set; }
    public string? Status            { get; set; }
    public string? SortField         { get; set; }
    public int     SortOrder         { get; set; } = -1;
    public int     Page              { get; set; } = 1;
    public int     PageSize          { get; set; } = 10;
}
