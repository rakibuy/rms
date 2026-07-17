// ============================================
// MenuRepository.cs
// ============================================
using Uyteck.Core.Entities;
using Uyteck.Core.Enums;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class MenuRepository : Repository<Menu>, IMenuRepository
{
    public MenuRepository(ApplicationDbContext context) : base(context) { }

    public override async Task<IEnumerable<Menu>> GetAllAsync()
    {
        return await _dbSet
            .Include(m => m.Category)
            .Where(m => m.IsDeleted == false)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();
    }

    public override async Task<Menu?> GetByIdAsync(int id)
    {
        return await _dbSet
            .Include(m => m.Category)
            .Include(m => m.InverseParentMenu)
            .FirstOrDefaultAsync(m => m.Id == id && m.IsDeleted == false);
    }

    public async Task<IEnumerable<Menu>> GetMenuHierarchyAsync()
    {
        StoredProcedures.SP_GetMenuHierarchy.LogExecution();

        return await _dbSet
            .Include(m => m.Category)
            .Include(m => m.InverseParentMenu)
                .ThenInclude(c => c.Category)
            .Where(m => m.ParentMenuId == null && m.IsActive == true && m.IsDeleted == false)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IEnumerable<Menu>> GetMenusByParentIdAsync(int? parentId)
    {
        return await _dbSet
            .Include(m => m.InverseParentMenu)
            .Where(m => m.ParentMenuId == parentId && m.IsActive == true && m.IsDeleted == false)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();
    }

    public async Task<IEnumerable<Menu>> GetUserAuthorizedMenusAsync(int userId)
    {
        StoredProcedures.SP_GetUserAuthorizedMenus.LogExecution();

        // Get all menus that the user has access to via RoleMenuPermission
        var authorizedMenuIds = await _context.Set<RoleMenuPermission>()
            .Where(rmp => rmp.Role.UserRoles.Any(ur => ur.UserId == userId) 
                && rmp.IsDeleted == false)
            .Select(rmp => rmp.MenuId)
            .Distinct()
            .ToListAsync();

        // Get all menus including parent hierarchies with children
        var allMenus = await _dbSet
            .Include(m => m.Category)
            .Include(m => m.InverseParentMenu)
                .ThenInclude(c => c.Category)
            .Where(m => m.IsActive == true && m.IsDeleted == false)
            .ToListAsync();

        // Build hierarchical structure with accessible menus
        var accessibleMenus = new HashSet<int>(authorizedMenuIds);

        // Add all parent menus of accessible menus
        foreach (var menuId in authorizedMenuIds.ToList())
        {
            var menu = allMenus.FirstOrDefault(m => m.Id == menuId);
            while (menu?.ParentMenuId != null)
            {
                accessibleMenus.Add(menu.ParentMenuId.Value);
                menu = allMenus.FirstOrDefault(m => m.Id == menu.ParentMenuId);
            }
        }

        // Filter accessible menus
        var filteredMenus = allMenus
            .Where(m => accessibleMenus.Contains(m.Id))
            .ToList();

        // Recursively filter children to only show accessible ones
        foreach (var menu in filteredMenus)
        {
            if (menu.InverseParentMenu != null && menu.InverseParentMenu.Any())
            {
                // Keep only accessible children
                var accessibleChildren = menu.InverseParentMenu
                    .Where(child => accessibleMenus.Contains(child.Id))
                    .ToList();
                
                menu.InverseParentMenu.Clear();
                foreach (var child in accessibleChildren)
                {
                    menu.InverseParentMenu.Add(child);
                }
            }
        }

        // Return only TOP-LEVEL menus (parentId == null)
        // Children will be in InverseParentMenu navigation property
        return filteredMenus
            .Where(m => m.ParentMenuId == null)
            .OrderBy(m => m.DisplayOrder)
            .ToList();
    }

    public async Task<IEnumerable<Menu>> GetMenusByLevelAsync(int level)
    {
        return await _dbSet
            .Include(m => m.InverseParentMenu)
            .Where(m => m.Level == level && m.IsActive == true && m.IsDeleted == false)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync();
    }

    public async Task<int> GetMaxLevelAsync()
    {
        var maxLevel = await _dbSet
            .Where(m => m.IsActive == true && m.IsDeleted == false)
            .MaxAsync(m => (int?)m.Level);

        return maxLevel ?? 0;
    }

        public async Task<(IEnumerable<Menu> Items, int TotalCount)> GetPagedAsync(int pageNumber = 1, int pageSize = 10)
        {
            var query = _dbSet
                .Where(m => m.IsActive == true && m.IsDeleted == false)
                .OrderBy(m => m.DisplayOrder);

            var totalCount = await query.CountAsync();

            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }
    }