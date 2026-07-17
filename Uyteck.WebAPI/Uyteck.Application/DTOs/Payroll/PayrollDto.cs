namespace Uyteck.Application.DTOs.Payroll;

public class PayrollDto
{
    public int      Id                { get; set; }
    public int      EmployeeProfileId { get; set; }
    public string?  EmployeeName      { get; set; }
    public string?  EmployeeCode      { get; set; }
    public int      PeriodMonth       { get; set; }
    public int      PeriodYear        { get; set; }
    public decimal  BasicSalary       { get; set; }
    public decimal  OvertimeAmount    { get; set; }
    public decimal  Deductions        { get; set; }
    public decimal  Bonus             { get; set; }
    public decimal  NetSalary         { get; set; }
    public string   Status            { get; set; } = null!;
    public DateTime? PaidAt           { get; set; }
    public DateTime? CreatedAt        { get; set; }
    public DateTime? UpdatedAt        { get; set; }
}

public class GeneratePayrollDto
{
    public int  Month     { get; set; }
    public int  Year      { get; set; }
    public int? BranchId  { get; set; }
}

/// <summary>Result summary of a payroll generation run.</summary>
public class GeneratePayrollResultDto
{
    public int GeneratedCount { get; set; }
    public int SkippedCount   { get; set; }
    public List<PayrollDto> Payrolls { get; set; } = new();
}

public class PayrollFilterDto
{
    public int?    EmployeeProfileId { get; set; }
    public int?    BranchId          { get; set; }
    public int?    PeriodMonth       { get; set; }
    public int?    PeriodYear        { get; set; }
    public string? Status            { get; set; }
    public string? SortField         { get; set; }
    public int     SortOrder         { get; set; } = -1;
    public int     Page              { get; set; } = 1;
    public int     PageSize          { get; set; } = 10;
}

public class AdjustPayrollDto
{
    public decimal Deductions { get; set; }
    public decimal Bonus      { get; set; }
}
