namespace Uyteck.Application.DTOs.Auth;

/// <summary>
/// Menu-specific permissions - tells what permissions user has for a specific menu/page
/// Used in LoginResponseDto to provide detailed permission info to frontend
/// </summary>
public class MenuPermissionDto
{
    public int MenuId { get; set; }
    public string MenuTitle { get; set; } = string.Empty;
    public string? MenuUrl { get; set; }
    public string? MenuIcon { get; set; }
    
    /// <summary>
    /// List of permissions user has for this menu
    /// Example: ["READ", "CREATE", "UPDATE", "DELETE", "EXPORT"]
    /// </summary>
    public List<string> Permissions { get; set; } = new();
}
