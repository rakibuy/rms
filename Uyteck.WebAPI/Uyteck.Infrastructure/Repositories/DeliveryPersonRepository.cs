// ============================================
// DeliveryPersonRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class DeliveryPersonRepository : Repository<DeliveryPerson>, IDeliveryPersonRepository
{
    public DeliveryPersonRepository(ApplicationDbContext context) : base(context) { }

    public async Task<DeliveryPerson?> GetByIdWithBranchAsync(int id)
    {
        return await _dbSet
            .Include(d => d.Branch)
            .FirstOrDefaultAsync(d => d.Id == id && d.IsDeleted == false);
    }

    public async Task<(IEnumerable<DeliveryPerson> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(d => d.Branch)
            .Where(d => d.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(d => d.Name.ToLower().Contains(s) || d.Phone.ToLower().Contains(s));
        }

        if (branchId.HasValue)
        {
            query = query.Where(d => d.BranchId == branchId.Value);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(d => d.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<List<DeliveryPerson>> GetAvailableAsync(int branchId)
    {
        return await _dbSet
            .Where(d => d.IsDeleted == false && d.IsActive
                     && d.BranchId == branchId
                     && d.CurrentStatus == "AVAILABLE")
            .OrderBy(d => d.Name)
            .ToListAsync();
    }
}
