// ============================================
// SupplierRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class SupplierRepository : Repository<Supplier>, ISupplierRepository
{
    public SupplierRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(IEnumerable<Supplier> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet.Where(s => s.IsDeleted == false).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(x =>
                x.CompanyName.ToLower().Contains(s) ||
                (x.ContactPerson != null && x.ContactPerson.ToLower().Contains(s)) ||
                (x.Phone != null && x.Phone.ToLower().Contains(s)));
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(x => x.CompanyName);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
