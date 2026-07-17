// ============================================
// AddonRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class AddonRepository : Repository<Addon>, IAddonRepository
{
    public AddonRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Addon?> GetByNameAsync(string name)
    {
        return await _dbSet.FirstOrDefaultAsync(a => a.Name == name && a.IsDeleted == false);
    }

    public async Task<(IEnumerable<Addon> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet.Where(a => a.IsDeleted == false).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(a => a.Name.ToLower().Contains(s));
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(a => a.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
