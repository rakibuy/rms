namespace Uyteck.Application.DTOs.StockTransfer;

public class StockTransferDto
{
    public int      Id                  { get; set; }
    public int      FromBranchId        { get; set; }
    public string?  FromBranchName      { get; set; }
    public int      ToBranchId          { get; set; }
    public string?  ToBranchName        { get; set; }
    public int      FromRawMaterialId   { get; set; }
    public string?  RawMaterialName     { get; set; }
    public string?  Unit                { get; set; }
    public decimal  Quantity            { get; set; }
    public string   Status              { get; set; } = null!;
    public int      RequestedByUserId   { get; set; }
    public string?  RequestedByUserName { get; set; }
    public int?     ApprovedByUserId    { get; set; }
    public string?  ApprovedByUserName  { get; set; }
    public DateTime TransferDate        { get; set; }
    public DateTime? ReceivedDate       { get; set; }
    public string?  Notes               { get; set; }
    public DateTime? CreatedAt          { get; set; }
    public DateTime? UpdatedAt          { get; set; }
}

public class CreateStockTransferDto
{
    public int     FromBranchId      { get; set; }
    public int     ToBranchId        { get; set; }
    public int     FromRawMaterialId { get; set; }
    public decimal Quantity          { get; set; }
    public string? Notes             { get; set; }
}

public class StockTransferFilterDto
{
    public int?    BranchId  { get; set; }
    public string? Status    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
