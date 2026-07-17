namespace Uyteck.Application.DTOs.MembershipLevel;

public class MembershipLevelDto
{
    public int      Id                { get; set; }
    public string   Name              { get; set; } = null!;
    public int      MinPointsRequired { get; set; }
    public decimal  DiscountPercent   { get; set; }
    public bool     IsActive          { get; set; }
    public int      DisplayOrder      { get; set; }
    public DateTime? CreatedAt        { get; set; }
    public DateTime? UpdatedAt        { get; set; }
}

public class CreateMembershipLevelDto
{
    public string  Name              { get; set; } = null!;
    public int     MinPointsRequired { get; set; } = 0;
    public decimal DiscountPercent   { get; set; } = 0;
    public bool    IsActive          { get; set; } = true;
    public int     DisplayOrder      { get; set; } = 0;
}
