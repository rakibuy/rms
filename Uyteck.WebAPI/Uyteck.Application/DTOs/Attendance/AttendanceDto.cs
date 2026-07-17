namespace Uyteck.Application.DTOs.Attendance;

public class AttendanceDto
{
    public int      Id                { get; set; }
    public int      EmployeeProfileId { get; set; }
    public string?  EmployeeName      { get; set; }
    public string?  EmployeeCode      { get; set; }
    public DateTime Date              { get; set; }
    public DateTime? CheckInTime      { get; set; }
    public DateTime? CheckOutTime     { get; set; }
    public string   Status            { get; set; } = null!;
    public decimal? WorkedHours       { get; set; }
    public decimal  OvertimeHours     { get; set; }
    public string?  Notes             { get; set; }
    public DateTime? CreatedAt        { get; set; }
    public DateTime? UpdatedAt        { get; set; }
}

public class AttendanceFilterDto
{
    public int?      EmployeeProfileId { get; set; }
    public int?      BranchId          { get; set; }
    public DateTime? StartDate         { get; set; }
    public DateTime? EndDate           { get; set; }
    public string?   Status            { get; set; }
    public string?   SortField         { get; set; }
    public int       SortOrder         { get; set; } = -1;
    public int       Page              { get; set; } = 1;
    public int       PageSize          { get; set; } = 10;
}

/// <summary>Manual correction / admin backfill of an attendance row.</summary>
public class ManualAttendanceDto
{
    public int      EmployeeProfileId { get; set; }
    public DateTime Date              { get; set; }
    public string   Status            { get; set; } = null!;
    public DateTime? CheckInTime      { get; set; }
    public DateTime? CheckOutTime     { get; set; }
    public string?  Notes             { get; set; }
}
