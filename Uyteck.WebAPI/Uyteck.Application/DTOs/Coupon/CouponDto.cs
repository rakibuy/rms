namespace Uyteck.Application.DTOs.Coupon;

public class CouponDto
{
    public int      Id                    { get; set; }
    public string   Code                  { get; set; } = null!;
    public string?  Description           { get; set; }
    public string   DiscountType          { get; set; } = null!;
    public decimal  DiscountValue         { get; set; }
    public decimal? MinOrderAmount        { get; set; }
    public decimal? MaxDiscountAmount     { get; set; }
    public DateTime StartDate             { get; set; }
    public DateTime EndDate               { get; set; }
    public int?     UsageLimit            { get; set; }
    public int?     UsageLimitPerCustomer { get; set; }
    public int      UsedCount             { get; set; }
    public string   PromotionType         { get; set; } = null!;
    public int?     BranchId              { get; set; }
    public string?  BranchName            { get; set; }
    public bool     IsActive              { get; set; }
    public DateTime? CreatedAt            { get; set; }
    public DateTime? UpdatedAt            { get; set; }
}

public class CreateCouponDto
{
    public string   Code                  { get; set; } = null!;
    public string?  Description           { get; set; }
    public string   DiscountType          { get; set; } = "PERCENT";
    public decimal  DiscountValue         { get; set; }
    public decimal? MinOrderAmount        { get; set; }
    public decimal? MaxDiscountAmount     { get; set; }
    public DateTime StartDate             { get; set; }
    public DateTime EndDate               { get; set; }
    public int?     UsageLimit            { get; set; }
    public int?     UsageLimitPerCustomer { get; set; }
    public string   PromotionType         { get; set; } = "STANDARD";
    public int?     BranchId              { get; set; }
    public bool     IsActive              { get; set; } = true;
}

public class CouponFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class ValidateCouponDto
{
    public string  Code       { get; set; } = null!;
    public int?    BranchId   { get; set; }
    public decimal SubTotal   { get; set; }
    public int?    CustomerId { get; set; }
}

public class CouponValidationResultDto
{
    public bool       IsValid        { get; set; }
    public string     Message        { get; set; } = null!;
    public decimal    DiscountAmount { get; set; }
    public CouponDto? Coupon         { get; set; }
    /// <summary>True for BOGO/HAPPY_HOUR promotion types — the date-window check passed but
    /// item-level logic (free item / time-of-day) is not automated and needs manual POS verification.</summary>
    public bool       NeedsManualVerification { get; set; }
}
