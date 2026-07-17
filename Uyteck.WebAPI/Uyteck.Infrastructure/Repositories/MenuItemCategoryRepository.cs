// ============================================
// MenuItemCategoryRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class MenuItemCategoryRepository : Repository<MenuItemCategory>, IMenuItemCategoryRepository
{
    public MenuItemCategoryRepository(ApplicationDbContext context) : base(context) { }

    public async Task<MenuItemCategory?> GetByNameAsync(string name)
    {
        return await _dbSet.FirstOrDefaultAsync(c => c.Name == name && c.IsDeleted == false);
    }

    public async Task<MenuItemCategory?> GetByIdWithBranchAsync(int id)
    {
        return await _dbSet
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsDeleted == false);
    }

    public async Task<(IEnumerable<MenuItemCategory> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(c => c.Branch)
            .Where(c => c.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(s) ||
                (c.Description != null && c.Description.ToLower().Contains(s)));
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
