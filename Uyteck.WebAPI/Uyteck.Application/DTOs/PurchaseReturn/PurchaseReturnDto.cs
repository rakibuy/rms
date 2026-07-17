namespace Uyteck.Application.DTOs.PurchaseReturn;

public class PurchaseReturnDto
{
    public int      Id                  { get; set; }
    public int      PurchaseOrderId     { get; set; }
    public string?  PurchaseOrderNumber { get; set; }
    public int      RawMaterialId       { get; set; }
    public string?  RawMaterialName     { get; set; }
    public decimal  Quantity            { get; set; }
    public string?  Reason              { get; set; }
    public decimal? RefundAmount        { get; set; }
    public DateTime ReturnDate          { get; set; }
}

public class CreatePurchaseReturnDto
{
    public int      PurchaseOrderId { get; set; }
    public int      RawMaterialId   { get; set; }
    public decimal  Quantity        { get; set; }
    public string?  Reason          { get; set; }
    public decimal? RefundAmount    { get; set; }
}
