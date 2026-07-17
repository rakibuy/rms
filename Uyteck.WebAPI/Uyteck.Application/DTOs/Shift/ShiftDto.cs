namespace Uyteck.Application.DTOs.Shift;

public class ShiftDto
{
    public int      Id         { get; set; }
    public string   Name       { get; set; } = null!;
    public TimeSpan StartTime  { get; set; }
    public TimeSpan EndTime    { get; set; }
    public int?     BranchId   { get; set; }
    public string?  BranchName { get; set; }
    public bool     IsActive   { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateShiftDto
{
    public string   Name      { get; set; } = null!;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime   { get; set; }
    public int?     BranchId  { get; set; }
    public bool     IsActive  { get; set; } = true;
}

public class ShiftAssignmentDto
{
    public int      Id                  { get; set; }
    public int      EmployeeProfileId   { get; set; }
    public string?  EmployeeName        { get; set; }
    public string?  EmployeeCode        { get; set; }
    public int      ShiftId             { get; set; }
    public string?  ShiftName           { get; set; }
    public TimeSpan? ShiftStartTime     { get; set; }
    public TimeSpan? ShiftEndTime       { get; set; }
    public DateTime Date                { get; set; }
    public DateTime? CreatedAt          { get; set; }
}

public class CreateShiftAssignmentDto
{
    public int      EmployeeProfileId { get; set; }
    public int      ShiftId           { get; set; }
    public DateTime Date              { get; set; }
}

public class ShiftAssignmentFilterDto
{
    public int?      EmployeeProfileId { get; set; }
    public int?      ShiftId           { get; set; }
    public DateTime? StartDate         { get; set; }
    public DateTime? EndDate           { get; set; }
}
