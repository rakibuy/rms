using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IRoleRepository : IRepository<Role>
{
    Task<Role?> GetByNameAsync(string name);
    Task<Role?> GetRoleWithPermissionsAsync(int roleId);
    Task<IEnumerable<Role>> GetRoleHierarchyAsync(int roleId);
    Task<IEnumerable<Role>> GetChildRolesAsync(int parentRoleId);
    Task AssignPermissionsToRoleAsync(int roleId, IEnumerable<int> permissionIds, int grantedBy);
    Task RemovePermissionsFromRoleAsync(int roleId, IEnumerable<int> permissionIds);
    Task<(IEnumerable<Role> Items, int TotalCount)> GetPagedAsync(int pageNumber = 1, int pageSize = 10);
}