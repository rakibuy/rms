namespace Uyteck.Application.DTOs.Table;

public class TableDto
{
    public int      Id                { get; set; }
    public string   TableNumber       { get; set; } = null!;
    public int      Capacity          { get; set; }
    public string?  Floor             { get; set; }
    public string?  Area              { get; set; }
    public string   Status            { get; set; } = null!;
    public int      BranchId          { get; set; }
    public string?  BranchName        { get; set; }
    public int?     MergedIntoTableId { get; set; }
    public string?  MergedIntoTableNumber { get; set; }
    public bool     IsActive          { get; set; }
    public DateTime? CreatedAt        { get; set; }
    public DateTime? UpdatedAt        { get; set; }
}

public class CreateTableDto
{
    public string  TableNumber { get; set; } = null!;
    public int     Capacity    { get; set; }
    public string? Floor       { get; set; }
    public string? Area        { get; set; }
    public string  Status      { get; set; } = "AVAILABLE";
    public int     BranchId    { get; set; }
    public bool    IsActive    { get; set; } = true;
}

public class TableFilterDto
{
    public string? Search    { get; set; }
    public int?    BranchId  { get; set; }
    public string? Status    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class MergeTableDto
{
    public int TargetTableId { get; set; }
}

public class TransferTableDto
{
    public int ToTableId { get; set; }
}
