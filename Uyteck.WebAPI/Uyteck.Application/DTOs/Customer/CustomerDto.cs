namespace Uyteck.Application.DTOs.Customer;

public class CustomerDto
{
    public int      Id                    { get; set; }
    public string   Name                  { get; set; } = null!;
    public string   Phone                 { get; set; } = null!;
    public string?  Email                 { get; set; }
    public string?  Address               { get; set; }
    public DateTime? Birthday             { get; set; }
    public DateTime? Anniversary          { get; set; }
    public int      LoyaltyPoints         { get; set; }
    public decimal  WalletBalance         { get; set; }
    public int?     MembershipLevelId     { get; set; }
    public string?  MembershipLevelName   { get; set; }
    public int?     ReferredByCustomerId  { get; set; }
    public string?  ReferredByCustomerName{ get; set; }
    public bool     IsActive              { get; set; }
    public DateTime? CreatedAt            { get; set; }
    public DateTime? UpdatedAt            { get; set; }
}

public class CreateCustomerDto
{
    public string   Name                 { get; set; } = null!;
    public string   Phone                { get; set; } = null!;
    public string?  Email                { get; set; }
    public string?  Address              { get; set; }
    public DateTime? Birthday            { get; set; }
    public DateTime? Anniversary         { get; set; }
    public int?     MembershipLevelId    { get; set; }
    public int?     ReferredByCustomerId { get; set; }
    public bool     IsActive             { get; set; } = true;
}

public class CustomerFilterDto
{
    public string? Search    { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}

public class TopUpWalletDto
{
    public decimal Amount { get; set; }
}

public class RedeemPointsDto
{
    public int Points { get; set; }
}

public class RedeemPointsResultDto
{
    public bool    Success        { get; set; }
    public string  Message        { get; set; } = null!;
    public decimal DiscountAmount { get; set; }
    public int     RemainingPoints{ get; set; }
}

public class CustomerOrderHistoryItemDto
{
    public int      OrderId       { get; set; }
    public string   OrderNumber   { get; set; } = null!;
    public string   Status        { get; set; } = null!;
    public string   PaymentStatus { get; set; } = null!;
    public decimal  TotalAmount   { get; set; }
    public DateTime? CreatedAt    { get; set; }
}

public class CustomerFavoriteItemDto
{
    public int    MenuItemId   { get; set; }
    public string MenuItemName { get; set; } = null!;
    public int    TimesOrdered { get; set; }
    public int    TotalQuantity{ get; set; }
}
