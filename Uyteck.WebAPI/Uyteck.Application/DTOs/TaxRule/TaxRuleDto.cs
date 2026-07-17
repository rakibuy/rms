namespace Uyteck.Application.DTOs.TaxRule;

public class TaxRuleDto
{
    public int       Id          { get; set; }
    public string    Name        { get; set; } = null!;
    public string    RuleType    { get; set; } = null!;
    public decimal   RatePercent { get; set; }
    public int?      BranchId    { get; set; }
    public string?   BranchName  { get; set; }
    public bool      IsDefault   { get; set; }
    public bool      IsActive    { get; set; }
    public DateTime? CreatedAt   { get; set; }
    public DateTime? UpdatedAt   { get; set; }
}

public class CreateTaxRuleDto
{
    public string  Name        { get; set; } = null!;
    public string  RuleType    { get; set; } = "VAT";
    public decimal RatePercent { get; set; }
    public int?    BranchId    { get; set; }
    public bool    IsDefault   { get; set; } = false;
    public bool    IsActive    { get; set; } = true;
}

public class ComputeTaxDto
{
    public int?      BranchId { get; set; }
    public decimal   Subtotal { get; set; }
    public List<int> RuleIds  { get; set; } = new();
}

public class ComputeTaxResultItemDto
{
    public int     RuleId      { get; set; }
    public string  Name        { get; set; } = null!;
    public string  RuleType    { get; set; } = null!;
    public decimal RatePercent { get; set; }
    public decimal Amount      { get; set; }
}

public class ComputeTaxResultDto
{
    public List<ComputeTaxResultItemDto> Items      { get; set; } = new();
    public decimal                       Subtotal   { get; set; }
    public decimal                       GrandTotalTax { get; set; }
}
