namespace Uyteck.Application.DTOs.Menu;

public class MenuDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? Icon { get; set; }
    public string MenuType { get; set; } = "CHILD";
    public int? ParentMenuId { get; set; }
    public int Level { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public List<MenuDto> SubMenus { get; set; } = new();
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateMenuDto
{
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? Icon { get; set; }
    public string MenuType { get; set; } = "CHILD";
    public int? ParentMenuId { get; set; }
    public int? CategoryId { get; set; }
    public int DisplayOrder { get; set; } = 0;
}

public class UpdateMenuDto
{
    public string Title { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? Icon { get; set; }
    public string MenuType { get; set; } = "CHILD";
    public int? ParentMenuId { get; set; }
    public int? CategoryId { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
