// ============================================
// RoleRepository.cs
// ============================================
using Uyteck.Core.Entities;
using Uyteck.Core.Enums;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class RoleRepository : Repository<Role>, IRoleRepository
{
    public RoleRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Role?> GetByNameAsync(string name)
    {
        return await _dbSet
            .Include(r => r.RoleMenuPermissions)
            .ThenInclude(rmp => rmp.Menu)
            .FirstOrDefaultAsync(r => r.Name == name && r.IsDeleted == false);
    }

    public async Task<Role?> GetRoleWithPermissionsAsync(int roleId)
    {
        return await _dbSet
            .Include(r => r.RoleMenuPermissions)
            .ThenInclude(rmp => rmp.Menu)
            .FirstOrDefaultAsync(r => r.Id == roleId && r.IsDeleted == false);
    }

    public async Task<IEnumerable<Role>> GetRoleHierarchyAsync(int roleId)
    {
        StoredProcedures.SP_GetRoleHierarchy.LogExecution();

        var roles = new List<Role>();
        var role = await _dbSet
            .Include(r => r.ParentRole)
            .FirstOrDefaultAsync(r => r.Id == roleId);

        while (role != null)
        {
            roles.Add(role);
            if (role.ParentRoleId.HasValue)
            {
                role = await _dbSet
                    .Include(r => r.ParentRole)
                    .FirstOrDefaultAsync(r => r.Id == role.ParentRoleId.Value);
            }
            else
            {
                role = null;
            }
        }

        return roles;
    }

    public async Task<IEnumerable<Role>> GetChildRolesAsync(int parentRoleId)
    {
        return await _dbSet
            .Include(r => r.RoleMenuPermissions)
            .Where(r => r.ParentRoleId == parentRoleId && r.IsDeleted == false)
            .ToListAsync();
    }

    public async Task AssignPermissionsToRoleAsync(int roleId, IEnumerable<int> permissionIds, int grantedBy)
    {
        StoredProcedures.SP_AssignPermissionsToRole.LogExecution();

        // This method is deprecated with new schema
        // Use RoleMenuPermissionRepository.BulkAssignPermissionsAsync instead
        throw new NotImplementedException("Use RoleMenuPermissionRepository for permission assignment");
    }

    public async Task RemovePermissionsFromRoleAsync(int roleId, IEnumerable<int> permissionIds)
    {
        // This method is deprecated with new schema
        throw new NotImplementedException("Use RoleMenuPermissionRepository for permission removal");
    }

    public async Task<(IEnumerable<Role> Items, int TotalCount)> GetPagedAsync(int pageNumber = 1, int pageSize = 10)
    {
        var query = _dbSet
            .Where(r => r.IsDeleted == false)
            .Include(r => r.RoleMenuPermissions)
            .ThenInclude(rmp => rmp.Menu)
            .OrderBy(r => r.Name);

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }
}