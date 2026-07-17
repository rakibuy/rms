using Uyteck.Core.Entities;
using Uyteck.Core.Enums;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class RoleMenuPermissionRepository : Repository<RoleMenuPermission>, IRoleMenuPermissionRepository
{
    public RoleMenuPermissionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<RoleMenuPermission>> GetByRoleIdAsync(int roleId)
    {
        StoredProcedures.SP_GetUserMenuPermissions.LogExecution();

        return await _dbSet
            .Include(rmp => rmp.Menu)
            .Include(rmp => rmp.Role)
            .Where(rmp => rmp.RoleId == roleId && rmp.IsDeleted == false)
            .ToListAsync();
    }

    public async Task<IEnumerable<RoleMenuPermission>> GetByMenuIdAsync(int menuId)
    {
        return await _dbSet
            .Include(rmp => rmp.Role)
            .Where(rmp => rmp.MenuId == menuId && rmp.IsDeleted == false)
            .ToListAsync();
    }

    public async Task<IEnumerable<RoleMenuPermission>> GetByRoleAndMenuAsync(int roleId, int menuId)
    {
        return await _dbSet
            .Where(rmp => rmp.RoleId == roleId 
                && rmp.MenuId == menuId 
                && rmp.IsDeleted == false)
            .ToListAsync();
    }

    public async Task<bool> HasPermissionAsync(int roleId, int menuId, string permissionType)
    {
        StoredProcedures.SP_CheckUserPermission.LogExecution();

        return await _dbSet
            .AnyAsync(rmp => rmp.RoleId == roleId 
                && rmp.MenuId == menuId 
                && rmp.PermissionType == permissionType 
                && rmp.IsDeleted == false);
    }

    public async Task BulkAssignPermissionsAsync(int roleId, int menuId, IEnumerable<string> permissionTypes, int grantedBy)
    {
        StoredProcedures.SP_BulkAssignPermissions.LogExecution();

        // Remove existing permissions for this role-menu combination
        var existing = await _dbSet
            .Where(rmp => rmp.RoleId == roleId && rmp.MenuId == menuId)
            .ToListAsync();

        _dbSet.RemoveRange(existing);

        // Add new permissions
        foreach (var permType in permissionTypes)
        {
            await _dbSet.AddAsync(new RoleMenuPermission
            {
                RoleId = roleId,
                MenuId = menuId,
                PermissionType = permType,
                GrantedBy = grantedBy,
                GrantedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            });
        }
    }

    public async Task RemovePermissionAsync(int roleId, int menuId, string permissionType)
    {
        var permission = await _dbSet
            .FirstOrDefaultAsync(rmp => rmp.RoleId == roleId 
                && rmp.MenuId == menuId 
                && rmp.PermissionType == permissionType);

        if (permission != null)
        {
            permission.IsDeleted = true;
            permission.UpdatedAt = DateTime.UtcNow;
        }
    }
}
