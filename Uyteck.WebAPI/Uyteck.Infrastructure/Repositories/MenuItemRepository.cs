// ============================================
// MenuItemRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class MenuItemRepository : Repository<MenuItem>, IMenuItemRepository
{
    public MenuItemRepository(ApplicationDbContext context) : base(context) { }

    public async Task<MenuItem?> GetByNameAsync(string name)
    {
        return await _dbSet.FirstOrDefaultAsync(i => i.Name == name && i.IsDeleted == false);
    }

    public async Task<MenuItem?> GetByIdWithDetailsAsync(int id)
    {
        return await _dbSet
            .Include(i => i.Category)
            .Include(i => i.Branch)
            .Include(i => i.Variants)
            .Include(i => i.MenuItemAddons)
            .FirstOrDefaultAsync(i => i.Id == id && i.IsDeleted == false);
    }

    public async Task<(IEnumerable<MenuItem> Items, int TotalCount)> GetPagedAsync(
        string? search, int? categoryId, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(i => i.Category)
            .Include(i => i.Branch)
            .Include(i => i.Variants)
            .Include(i => i.MenuItemAddons)
            .Where(i => i.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(i =>
                i.Name.ToLower().Contains(s) ||
                (i.Description != null && i.Description.ToLower().Contains(s)) ||
                (i.Sku != null && i.Sku.ToLower().Contains(s)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(i => i.CategoryId == categoryId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(i => i.BranchId == branchId.Value);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(i => i.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
