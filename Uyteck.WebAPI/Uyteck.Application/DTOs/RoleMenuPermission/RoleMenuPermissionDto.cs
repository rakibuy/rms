namespace Uyteck.Application.DTOs.RoleMenuPermission;

public class RoleMenuPermissionDto
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public int MenuId { get; set; }
    public string MenuTitle { get; set; } = string.Empty;
    public string PermissionType { get; set; } = string.Empty;
    public DateTime? GrantedAt { get; set; }
    public int? GrantedBy { get; set; }
}

public class CreateRoleMenuPermissionDto
{
    public int RoleId { get; set; }
    public int MenuId { get; set; }
    public string PermissionType { get; set; } = string.Empty;
    public int GrantedBy { get; set; }
}

public class UpdateRoleMenuPermissionDto
{
    public int RoleId { get; set; }
    public int MenuId { get; set; }
    public string PermissionType { get; set; } = string.Empty;
}

public class BulkAssignPermissionsDto
{
    public int RoleId { get; set; }
    public int MenuId { get; set; }
    public List<string> PermissionTypes { get; set; } = new();
    public int GrantedBy { get; set; }
}

public class RolePermissionsGridDto
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public List<RoleMenuPermissionGridItemDto> MenuPermissions { get; set; } = new();
}

/// <summary>
/// Menu permission details for role permissions grid
/// Used internally for grid display
/// </summary>
public class RoleMenuPermissionGridItemDto
{
    public int    MenuId       { get; set; }
    public string MenuTitle    { get; set; } = string.Empty;
    public string? CategoryName { get; set; }   // used for grouping in the UI
    public int    MenuLevel    { get; set; } = 1;  // 1 = parent, 2 = child
    public int?   ParentMenuId { get; set; }
    public bool CanCreate  { get; set; }
    public bool CanRead    { get; set; }
    public bool CanUpdate  { get; set; }
    public bool CanDelete  { get; set; }
    public bool CanExport  { get; set; }
    public bool CanImport  { get; set; }
    public bool CanApprove { get; set; }
    public bool CanAssign  { get; set; }
}

public class SaveRolePermissionsDto
{
    public int RoleId { get; set; }
    public List<MenuPermissionUpdateDto> MenuPermissions { get; set; } = new();
    public int GrantedBy { get; set; }
}

public class MenuPermissionUpdateDto
{
    public int MenuId { get; set; }
    public bool CanCreate { get; set; }
    public bool CanRead { get; set; }
    public bool CanUpdate { get; set; }
    public bool CanDelete { get; set; }
    public bool CanExport { get; set; }
    public bool CanImport { get; set; }
    public bool CanApprove { get; set; }
    public bool CanAssign { get; set; }
}
