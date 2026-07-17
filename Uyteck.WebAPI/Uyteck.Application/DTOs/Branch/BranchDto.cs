namespace Uyteck.Application.DTOs.Branch;

public class BranchDto
{
    public int      Id            { get; set; }
    public string   Name          { get; set; } = null!;
    public string   Code          { get; set; } = null!;
    public string?  Address       { get; set; }
    public string?  Phone         { get; set; }
    public string?  Email         { get; set; }
    public int?     ManagerUserId { get; set; }
    public string?  ManagerName   { get; set; }
    public bool     IsActive      { get; set; }
    public DateTime? CreatedAt    { get; set; }
    public DateTime? UpdatedAt    { get; set; }
}

public class CreateBranchDto
{
    public string  Name          { get; set; } = null!;
    public string  Code          { get; set; } = null!;
    public string? Address       { get; set; }
    public string? Phone         { get; set; }
    public string? Email         { get; set; }
    public int?    ManagerUserId { get; set; }
    public bool    IsActive      { get; set; } = true;
}

public class BranchFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
