namespace Uyteck.Core.DTOs;

public class MenuPermissionDetailsDto
{
    public int MenuId { get; set; }
    public string MenuTitle { get; set; } = string.Empty;
    public string? MenuUrl { get; set; }
    public string? MenuIcon { get; set; }
    public int? Level { get; set; }
    public int? ParentMenuId { get; set; }
    public int? DisplayOrder { get; set; }
    public List<string> Permissions { get; set; } = new();
}
