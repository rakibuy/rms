namespace Uyteck.Application.DTOs.PrintJob;

public class PrintJobDto
{
    public int      Id             { get; set; }
    public int?     PrinterId      { get; set; }
    public string?  PrinterName    { get; set; }
    public string   DocumentType   { get; set; } = null!;
    public string   ReferenceType  { get; set; } = null!;
    public int      ReferenceId    { get; set; }
    public string   Status         { get; set; } = null!;
    public DateTime? CreatedAt     { get; set; }
}

public class PrintJobFilterDto
{
    public int?      BranchId  { get; set; }
    public DateTime? DateFrom  { get; set; }
    public DateTime? DateTo    { get; set; }
    public string?   SortField { get; set; }
    public int       SortOrder { get; set; } = -1;
    public int       Page      { get; set; } = 1;
    public int       PageSize  { get; set; } = 10;
}
