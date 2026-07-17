namespace Uyteck.Application.DTOs.EmployeeProfile;

public class EmployeeProfileDto
{
    public int      Id                     { get; set; }
    public int      UserId                 { get; set; }
    public string?  UserFullName           { get; set; }
    public string?  Username               { get; set; }
    public string?  Email                  { get; set; }
    public string   EmployeeCode           { get; set; } = null!;
    public DateTime JoiningDate            { get; set; }
    public string   Designation            { get; set; } = null!;
    public decimal  BasicSalary            { get; set; }
    public decimal? HourlyRate             { get; set; }
    public int      BranchId               { get; set; }
    public string?  BranchName             { get; set; }
    public string?  EmergencyContactName   { get; set; }
    public string?  EmergencyContactPhone  { get; set; }
    public bool     IsActive               { get; set; }
    public DateTime? CreatedAt             { get; set; }
    public DateTime? UpdatedAt             { get; set; }
}

public class CreateEmployeeProfileDto
{
    public int      UserId                { get; set; }
    public DateTime JoiningDate            { get; set; } = DateTime.UtcNow;
    public string   Designation            { get; set; } = null!;
    public decimal  BasicSalary            { get; set; }
    public decimal? HourlyRate             { get; set; }
    public int      BranchId               { get; set; }
    public string?  EmergencyContactName   { get; set; }
    public string?  EmergencyContactPhone  { get; set; }
    public bool     IsActive               { get; set; } = true;
}

public class UpdateEmployeeProfileDto
{
    public DateTime JoiningDate            { get; set; }
    public string   Designation            { get; set; } = null!;
    public decimal  BasicSalary            { get; set; }
    public decimal? HourlyRate             { get; set; }
    public int      BranchId               { get; set; }
    public string?  EmergencyContactName   { get; set; }
    public string?  EmergencyContactPhone  { get; set; }
    public bool     IsActive               { get; set; }
}

public class EmployeeProfileFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
