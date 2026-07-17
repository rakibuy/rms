using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IRoleMenuPermissionRepository : IRepository<RoleMenuPermission>
{
    Task<IEnumerable<RoleMenuPermission>> GetByRoleIdAsync(int roleId);
    Task<IEnumerable<RoleMenuPermission>> GetByMenuIdAsync(int menuId);
    Task<IEnumerable<RoleMenuPermission>> GetByRoleAndMenuAsync(int roleId, int menuId);
    Task<bool> HasPermissionAsync(int roleId, int menuId, string permissionType);
    Task BulkAssignPermissionsAsync(int roleId, int menuId, IEnumerable<string> permissionTypes, int grantedBy);
    Task RemovePermissionAsync(int roleId, int menuId, string permissionType);
}
