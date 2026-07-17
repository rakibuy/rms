namespace Uyteck.Application.DTOs.Auth;

/// <summary>
/// Represents a permission with its associated menu information
/// Used to display which menus/pages the user can access and what actions they can perform
/// </summary>
public class UserPermissionDto
{
    /// <summary>
    /// Menu/Page ID
    /// </summary>
    public int MenuId { get; set; }

    /// <summary>
    /// Menu/Page Title (e.g., "Users", "Reports", "Dashboard")
    /// </summary>
    public string MenuTitle { get; set; } = string.Empty;

    /// <summary>
    /// Menu/Page URL (e.g., "/admin/users", "/reports")
    /// </summary>
    public string? MenuUrl { get; set; }

    /// <summary>
    /// Menu Icon
    /// </summary>
    public string? MenuIcon { get; set; }

    /// <summary>
    /// List of permissions for this menu (CREATE, READ, UPDATE, DELETE)
    /// </summary>
    public List<string> Permissions { get; set; } = new();

    /// <summary>
    /// Menu Level (for hierarchical navigation)
    /// </summary>
    public int? Level { get; set; }

    /// <summary>
    /// Parent Menu ID (for nested menus)
    /// </summary>
    public int? ParentMenuId { get; set; }

    /// <summary>
    /// Display order in navigation
    /// </summary>
    public int? DisplayOrder { get; set; }
}
