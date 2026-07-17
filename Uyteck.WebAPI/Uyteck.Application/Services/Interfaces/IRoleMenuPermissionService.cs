using Uyteck.Application.DTOs.RoleMenuPermission;

namespace Uyteck.Application.Services.Interfaces;

public interface IRoleMenuPermissionService
{
    // Original methods
    Task<List<string>> GetRolePermissionsAsync(int roleId);
    Task<List<string>> GetMenuPermissionsAsync(int menuId);
    Task<bool> AssignPermissionsAsync(int roleId, int menuId, List<string> permissions, int grantedBy);
    Task<bool> RemovePermissionAsync(int roleId, int menuId, string permission);
    Task<bool> HasPermissionAsync(int roleId, int menuId, string permission);

    // CRUD methods
    Task<RoleMenuPermissionDto?> GetByIdAsync(int id);
    Task<List<RoleMenuPermissionDto>> GetAllAsync();
    Task<List<RoleMenuPermissionDto>> GetByRoleIdDetailedAsync(int roleId);
    Task<List<RoleMenuPermissionDto>> GetByMenuIdDetailedAsync(int menuId);
    Task<RolePermissionsGridDto> GetRolePermissionsGridAsync(int roleId);
    Task<RoleMenuPermissionDto> CreateAsync(CreateRoleMenuPermissionDto dto);
    Task<RoleMenuPermissionDto?> UpdateAsync(int id, UpdateRoleMenuPermissionDto dto);
    Task<bool> DeleteAsync(int id);
    Task<bool> SaveRolePermissionsAsync(SaveRolePermissionsDto dto);
}
