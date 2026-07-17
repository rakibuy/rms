// ============================================
// RecipeRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class RecipeRepository : Repository<Recipe>, IRecipeRepository
{
    public RecipeRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Recipe> DetailsQuery() =>
        _dbSet
            .Include(r => r.MenuItem)
            .Include(r => r.Ingredients).ThenInclude(i => i.RawMaterial);

    public async Task<Recipe?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Recipe?> GetByMenuItemIdAsync(int menuItemId)
    {
        return await DetailsQuery().FirstOrDefaultAsync(r => r.MenuItemId == menuItemId);
    }

    public async Task<(IEnumerable<Recipe> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(r => r.MenuItem)
            .Include(r => r.Ingredients).ThenInclude(i => i.RawMaterial)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(r => r.MenuItem.Name.ToLower().Contains(s));
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(r => r.MenuItem.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
