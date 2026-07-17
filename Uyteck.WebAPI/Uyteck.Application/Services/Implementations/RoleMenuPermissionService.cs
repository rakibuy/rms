using AutoMapper;
using Uyteck.Application.DTOs.RoleMenuPermission;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class RoleMenuPermissionService : IRoleMenuPermissionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<RoleMenuPermissionService> _logger;
    private readonly IPermissionCacheInvalidator _permissionCache;

    public RoleMenuPermissionService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<RoleMenuPermissionService> logger,
        IPermissionCacheInvalidator permissionCache)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _permissionCache = permissionCache;
    }

    /// <summary>
    /// Invalidate the cached permissions of every user in <paramref name="roleId"/>, so a
    /// role-permission change applies immediately instead of after the 15-min cache TTL.
    /// </summary>
    private async Task InvalidateRoleUsersAsync(int roleId)
    {
        var userIds = (await _unitOfWork.Repository<UserRole>().FindAsync(ur => ur.RoleId == roleId))
            .Select(ur => ur.UserId)
            .ToList();
        _permissionCache.InvalidateUsers(userIds);
    }

    public async Task<List<string>> GetRolePermissionsAsync(int roleId)
    {
        var permissions = await _unitOfWork.RoleMenuPermissions.GetByRoleIdAsync(roleId);
        return permissions
            .Select(p => p.PermissionType.ToString())
            .Distinct()
            .ToList();
    }

    public async Task<List<string>> GetMenuPermissionsAsync(int menuId)
    {
        var permissions = await _unitOfWork.RoleMenuPermissions.GetByMenuIdAsync(menuId);
        return permissions
            .Select(p => p.PermissionType)
            .Distinct()
            .ToList();
    }

    public async Task<bool> AssignPermissionsAsync(int roleId, int menuId, List<string> permissions, int grantedBy)
    {
        try
        {
            await _unitOfWork.RoleMenuPermissions.BulkAssignPermissionsAsync(roleId, menuId, permissions, grantedBy);
            await _unitOfWork.SaveChangesAsync();
            await InvalidateRoleUsersAsync(roleId);

            _logger.LogInformation("Assigned {Count} permissions to Role {RoleId} for Menu {MenuId}",
                permissions.Count, roleId, menuId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning permissions to Role {RoleId} for Menu {MenuId}", roleId, menuId);
            return false;
        }
    }

    public async Task<bool> RemovePermissionAsync(int roleId, int menuId, string permission)
    {
        try
        {
            await _unitOfWork.RoleMenuPermissions.RemovePermissionAsync(roleId, menuId, permission);
            await _unitOfWork.SaveChangesAsync();
            await InvalidateRoleUsersAsync(roleId);

            _logger.LogInformation("Removed permission {Permission} from Role {RoleId} for Menu {MenuId}",
                permission, roleId, menuId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing permission from Role {RoleId} for Menu {MenuId}", roleId, menuId);
            return false;
        }
    }

    public async Task<bool> HasPermissionAsync(int roleId, int menuId, string permission)
    {
        return await _unitOfWork.RoleMenuPermissions.HasPermissionAsync(roleId, menuId, permission);
    }

    // CRUD Methods
    public async Task<RoleMenuPermissionDto?> GetByIdAsync(int id)
    {
        var permission = await _unitOfWork.RoleMenuPermissions.GetByIdAsync(id);
        if (permission == null) return null;

        return new RoleMenuPermissionDto
        {
            Id = permission.Id,
            RoleId = permission.RoleId,
            RoleName = permission.Role?.Name ?? "",
            MenuId = permission.MenuId,
            MenuTitle = permission.Menu?.Title ?? "",
            PermissionType = permission.PermissionType.ToString(),
            GrantedAt = permission.GrantedAt,
            GrantedBy = permission.GrantedBy
        };
    }

    public async Task<List<RoleMenuPermissionDto>> GetAllAsync()
    {
        var permissions = await _unitOfWork.RoleMenuPermissions.GetAllAsync();
        return permissions.Select(p => new RoleMenuPermissionDto
        {
            Id = p.Id,
            RoleId = p.RoleId,
            RoleName = p.Role?.Name ?? "",
            MenuId = p.MenuId,
            MenuTitle = p.Menu?.Title ?? "",
            PermissionType = p.PermissionType.ToString(),
            GrantedAt = p.GrantedAt,
            GrantedBy = p.GrantedBy
        }).ToList();
    }

    public async Task<List<RoleMenuPermissionDto>> GetByRoleIdDetailedAsync(int roleId)
    {
        var permissions = await _unitOfWork.RoleMenuPermissions.GetByRoleIdAsync(roleId);
        return permissions.Select(p => new RoleMenuPermissionDto
        {
            Id = p.Id,
            RoleId = p.RoleId,
            RoleName = p.Role?.Name ?? "",
            MenuId = p.MenuId,
            MenuTitle = p.Menu?.Title ?? "",
            PermissionType = p.PermissionType.ToString(),
            GrantedAt = p.GrantedAt,
            GrantedBy = p.GrantedBy
        }).ToList();
    }

    public async Task<List<RoleMenuPermissionDto>> GetByMenuIdDetailedAsync(int menuId)
    {
        var permissions = await _unitOfWork.RoleMenuPermissions.GetByMenuIdAsync(menuId);
        return permissions.Select(p => new RoleMenuPermissionDto
        {
            Id = p.Id,
            RoleId = p.RoleId,
            RoleName = p.Role?.Name ?? "",
            MenuId = p.MenuId,
            MenuTitle = p.Menu?.Title ?? "",
            PermissionType = p.PermissionType.ToString(),
            GrantedAt = p.GrantedAt,
            GrantedBy = p.GrantedBy
        }).ToList();
    }

    public async Task<RolePermissionsGridDto> GetRolePermissionsGridAsync(int roleId)
    {
        var role = await _unitOfWork.Roles.GetByIdAsync(roleId);
        if (role == null)
        {
            throw new Exception($"Role with ID {roleId} not found");
        }

        var permissions = await _unitOfWork.RoleMenuPermissions.GetByRoleIdAsync(roleId);
        var allMenus = await _unitOfWork.Menus.GetAllAsync();

        var menuPermissions = allMenus
            .Where(m => m.IsDeleted == false)
            .OrderBy(m => m.Category?.DisplayOrder ?? 999)
            .ThenBy(m => m.Level)
            .ThenBy(m => m.DisplayOrder)
            .Select(menu =>
            {
                var menuPerms = permissions.Where(p => p.MenuId == menu.Id).ToList();
                return new RoleMenuPermissionGridItemDto
                {
                    MenuId       = menu.Id,
                    MenuTitle    = menu.Title,
                    CategoryName = menu.Category?.Name,
                    MenuLevel    = menu.Level ?? 1,
                    ParentMenuId = menu.ParentMenuId,
                    CanCreate  = menuPerms.Any(p => p.PermissionType == "CREATE"),
                    CanRead    = menuPerms.Any(p => p.PermissionType == "READ"),
                    CanUpdate  = menuPerms.Any(p => p.PermissionType == "UPDATE"),
                    CanDelete  = menuPerms.Any(p => p.PermissionType == "DELETE"),
                    CanExport  = menuPerms.Any(p => p.PermissionType == "EXPORT"),
                    CanImport  = menuPerms.Any(p => p.PermissionType == "IMPORT"),
                    CanApprove = menuPerms.Any(p => p.PermissionType == "APPROVE"),
                    CanAssign  = menuPerms.Any(p => p.PermissionType == "ASSIGN")
                };
            }).ToList();

        return new RolePermissionsGridDto
        {
            RoleId = role.Id,
            RoleName = role.Name,
            MenuPermissions = menuPermissions
        };
    }

    public async Task<RoleMenuPermissionDto> CreateAsync(CreateRoleMenuPermissionDto dto)
    {
        // Validate permission type format
        var validPermissionTypes = new[] { "CREATE", "READ", "UPDATE", "DELETE", "EXPORT", "IMPORT", "APPROVE", "ASSIGN" };
        if (!validPermissionTypes.Contains(dto.PermissionType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Invalid permission type: {dto.PermissionType}");
        }

        var permission = new RoleMenuPermission
        {
            RoleId = dto.RoleId,
            MenuId = dto.MenuId,
            PermissionType = dto.PermissionType,
            GrantedBy = dto.GrantedBy,
            GrantedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        await _unitOfWork.RoleMenuPermissions.AddAsync(permission);
        await _unitOfWork.SaveChangesAsync();
        await InvalidateRoleUsersAsync(dto.RoleId);

        _logger.LogInformation("Created permission {PermissionType} for Role {RoleId} and Menu {MenuId}",
            dto.PermissionType, dto.RoleId, dto.MenuId);

        // Reload to get navigation properties
        var created = await _unitOfWork.RoleMenuPermissions.GetByIdAsync(permission.Id);
        return await GetByIdAsync(created!.Id) ?? throw new Exception("Failed to retrieve created permission");
    }

    public async Task<RoleMenuPermissionDto?> UpdateAsync(int id, UpdateRoleMenuPermissionDto dto)
    {
        var permission = await _unitOfWork.RoleMenuPermissions.GetByIdAsync(id);
        if (permission == null) return null;

        // Validate permission type format
        var validPermissionTypes = new[] { "CREATE", "READ", "UPDATE", "DELETE", "EXPORT", "IMPORT", "APPROVE", "ASSIGN" };
        if (!validPermissionTypes.Contains(dto.PermissionType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Invalid permission type: {dto.PermissionType}");
        }

        var previousRoleId = permission.RoleId;

        permission.RoleId = dto.RoleId;
        permission.MenuId = dto.MenuId;
        permission.PermissionType = dto.PermissionType;
        permission.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.RoleMenuPermissions.UpdateAsync(permission);
        await _unitOfWork.SaveChangesAsync();

        // Invalidate both the old and new role's users (the row may have been moved to another role)
        await InvalidateRoleUsersAsync(previousRoleId);
        if (dto.RoleId != previousRoleId)
            await InvalidateRoleUsersAsync(dto.RoleId);

        _logger.LogInformation("Updated permission {Id}", id);

        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var permission = await _unitOfWork.RoleMenuPermissions.GetByIdAsync(id);
        if (permission == null) return false;

        var roleId = permission.RoleId;

        permission.IsDeleted = true;
        permission.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.RoleMenuPermissions.UpdateAsync(permission);
        await _unitOfWork.SaveChangesAsync();
        await InvalidateRoleUsersAsync(roleId);

        _logger.LogInformation("Deleted permission {Id}", id);

        return true;
    }

    public async Task<bool> SaveRolePermissionsAsync(SaveRolePermissionsDto dto)
    {
        try
        {
            // Get all current permissions for this role
            var existingPermissions = await _unitOfWork.RoleMenuPermissions.GetByRoleIdAsync(dto.RoleId);

            foreach (var menuPerm in dto.MenuPermissions)
            {
                var permissionTypes = new List<string>();
                if (menuPerm.CanCreate)  permissionTypes.Add("CREATE");
                if (menuPerm.CanRead)    permissionTypes.Add("READ");
                if (menuPerm.CanUpdate)  permissionTypes.Add("UPDATE");
                if (menuPerm.CanDelete)  permissionTypes.Add("DELETE");
                if (menuPerm.CanExport)  permissionTypes.Add("EXPORT");
                if (menuPerm.CanImport)  permissionTypes.Add("IMPORT");
                if (menuPerm.CanApprove) permissionTypes.Add("APPROVE");
                if (menuPerm.CanAssign)  permissionTypes.Add("ASSIGN");

                await _unitOfWork.RoleMenuPermissions.BulkAssignPermissionsAsync(
                    dto.RoleId, 
                    menuPerm.MenuId, 
                    permissionTypes, 
                    dto.GrantedBy);
            }

            await _unitOfWork.SaveChangesAsync();
            await InvalidateRoleUsersAsync(dto.RoleId);

            _logger.LogInformation("Saved permissions for Role {RoleId}", dto.RoleId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving permissions for Role {RoleId}", dto.RoleId);
            return false;
        }
    }
}
