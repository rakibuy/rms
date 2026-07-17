// ============================================
// UserRepository.cs
// ============================================
using Uyteck.Core.DTOs;
using Uyteck.Core.Entities;
using Uyteck.Core.Enums;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Uyteck.Infrastructure.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context) { }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == username && u.IsDeleted == false);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email && u.IsDeleted == false);
    }

    public async Task<User?> GetByUsernameOrEmailAsync(string usernameOrEmail)
    {
        return await _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u =>
                (u.Username == usernameOrEmail || u.Email == usernameOrEmail) && u.IsDeleted == false);
    }

    public async Task<IEnumerable<User>> GetUsersByRoleAsync(int roleId)
    {
        // Using Stored Procedure for complex query
        StoredProcedures.SP_GetUsersByRole.LogExecution();

        var users = await _dbSet
            .Include(u => u.UserRoleUsers)
            .Where(u => u.UserRoleUsers.Any(ur => ur.RoleId == roleId) && u.IsDeleted == false)
            .ToListAsync();

        return users;
    }

    public async Task<User?> GetUserWithRolesAsync(int userId)
    {
        return await _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .ThenInclude(r => r.RoleMenuPermissions)
            .ThenInclude(rmp => rmp.Menu)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == false);
    }

    public async Task<IEnumerable<User>> GetAllUsersWithRolesAsync()
    {
        return await _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .Where(u => u.IsDeleted == false)
            .ToListAsync();
    }

    /// <summary>
    /// Returns a DB-side IQueryable with roles/permissions included.
    /// Global soft-delete filter is applied automatically.
    /// Use with QueryableExtensions.ToPagedResultAsync() for efficient pagination.
    /// </summary>
    public IQueryable<User> QueryWithRoles()
    {
        return _dbSet
            .Include(u => u.UserRoleUsers)
            .ThenInclude(ur => ur.Role)
            .AsQueryable();
    }

    public async Task<IEnumerable<string>> GetUserPermissionsAsync(int userId)
    {
        // Using Stored Procedure for better performance
        StoredProcedures.SP_GetAllUserPermissions.LogExecution();

        try
        {
            var permissions = await _context.Set<RoleMenuPermission>()
                .Include(rmp => rmp.Role)
                .ThenInclude(r => r.UserRoles)
                .Where(rmp => rmp.Role.UserRoles.Any(ur => ur.UserId == userId) 
                    && (rmp.IsDeleted == false || rmp.IsDeleted == null))
                .Select(rmp => rmp.PermissionType)
                .Distinct()
                .ToListAsync();

            return permissions;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting user permissions: {ex.Message}");
            return new List<string>();
        }
    }

            public async Task<bool> HasPermissionAsync(int userId, string permissionCode)
            {
                // Using Stored Procedure
                StoredProcedures.SP_CheckUserPermission.LogExecution();

                try
                {
                    return await _context.Set<RoleMenuPermission>()
                        .Include(rmp => rmp.Role)
                        .ThenInclude(r => r.UserRoles)
                        .AnyAsync(rmp => rmp.PermissionType == permissionCode 
                            && rmp.Role.UserRoles.Any(ur => ur.UserId == userId) 
                            && (rmp.IsDeleted == false || rmp.IsDeleted == null));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error checking permission: {ex.Message}");
                    return false;
                }
            }

            public async Task<IEnumerable<MenuPermissionDetailsDto>> GetUserMenuPermissionsAsync(int userId)
            {
                try
                {
                    var menuPermissions = await _context.Set<RoleMenuPermission>()
                        .Include(rmp => rmp.Menu)
                        .Include(rmp => rmp.Role)
                        .ThenInclude(r => r.UserRoles)
                        .Where(rmp => rmp.Role.UserRoles.Any(ur => ur.UserId == userId) 
                            && (rmp.IsDeleted == false || rmp.IsDeleted == null)
                            && (rmp.Menu.IsDeleted == false || rmp.Menu.IsDeleted == null)
                            && (rmp.Menu.IsActive == true || rmp.Menu.IsActive == null))
                        .ToListAsync();

                    // Group by menu and collect all permissions for each menu
                    var groupedPermissions = menuPermissions
                        .GroupBy(rmp => new { rmp.Menu.Id, rmp.Menu.Title, rmp.Menu.Url, rmp.Menu.Icon, rmp.Menu.Level, rmp.Menu.ParentMenuId, rmp.Menu.DisplayOrder })
                        .Select(g => new MenuPermissionDetailsDto
                        {
                            MenuId = g.Key.Id,
                            MenuTitle = g.Key.Title,
                            MenuUrl = g.Key.Url,
                            MenuIcon = g.Key.Icon,
                            Level = g.Key.Level,
                            ParentMenuId = g.Key.ParentMenuId,
                            DisplayOrder = g.Key.DisplayOrder,
                            Permissions = g.Select(rmp => rmp.PermissionType).Distinct().ToList()
                        })
                        .ToList();

                    return groupedPermissions;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error getting user menu permissions: {ex.Message}");
                    return new List<MenuPermissionDetailsDto>();
                }
            }
        }