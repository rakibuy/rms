namespace Uyteck.Application.DTOs.Printer;

public class PrinterDto
{
    public int      Id             { get; set; }
    public string   Name           { get; set; } = null!;
    public string   PrinterType    { get; set; } = null!;
    public string?  ConnectionInfo { get; set; }
    public int      BranchId       { get; set; }
    public string?  BranchName     { get; set; }
    public bool     IsDefault      { get; set; }
    public bool     IsActive       { get; set; }
    public DateTime? CreatedAt     { get; set; }
    public DateTime? UpdatedAt     { get; set; }
}

public class CreatePrinterDto
{
    public string  Name           { get; set; } = null!;
    public string  PrinterType    { get; set; } = null!;
    public string? ConnectionInfo { get; set; }
    public int     BranchId       { get; set; }
    public bool    IsDefault      { get; set; } = false;
    public bool    IsActive       { get; set; } = true;
}

public class PrinterFilterDto
{
    public string? Search      { get; set; }
    public int?    BranchId    { get; set; }
    public string? PrinterType { get; set; }
    public string? SortField   { get; set; }
    public int     SortOrder   { get; set; } = 1;
    public int     Page        { get; set; } = 1;
    public int     PageSize    { get; set; } = 10;
}
