namespace Uyteck.Application.DTOs.IpRestriction;

public class IpRestrictionRuleDto
{
    public int       Id              { get; set; }
    public string    IpAddressOrCidr { get; set; } = null!;
    public bool      IsAllowed       { get; set; }
    public string?   Description     { get; set; }
    public bool      IsActive        { get; set; }
    public DateTime? CreatedAt       { get; set; }
    public DateTime? UpdatedAt       { get; set; }
}

public class CreateIpRestrictionRuleDto
{
    public string  IpAddressOrCidr { get; set; } = null!;
    public bool    IsAllowed       { get; set; }
    public string? Description     { get; set; }
    public bool    IsActive        { get; set; } = true;
}

public class IpRestrictionRuleFilterDto
{
    public string? Search    { get; set; }
    public bool?   IsAllowed { get; set; }
    public string? SortField { get; set; }
    public int     SortOrder { get; set; } = 1;
    public int     Page      { get; set; } = 1;
    public int     PageSize  { get; set; } = 10;
}
