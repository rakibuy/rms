// ============================================
// TableRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class TableRepository : Repository<RestaurantTable>, ITableRepository
{
    public TableRepository(ApplicationDbContext context) : base(context) { }

    public async Task<RestaurantTable?> GetByNumberAsync(string tableNumber, int branchId)
    {
        return await _dbSet.FirstOrDefaultAsync(t =>
            t.TableNumber == tableNumber && t.BranchId == branchId && t.IsDeleted == false);
    }

    public async Task<RestaurantTable?> GetByIdWithDetailsAsync(int id)
    {
        return await _dbSet
            .Include(t => t.Branch)
            .Include(t => t.MergedIntoTable)
            .FirstOrDefaultAsync(t => t.Id == id && t.IsDeleted == false);
    }

    public async Task<(IEnumerable<RestaurantTable> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(t => t.Branch)
            .Include(t => t.MergedIntoTable)
            .Where(t => t.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(t =>
                t.TableNumber.ToLower().Contains(s) ||
                (t.Floor != null && t.Floor.ToLower().Contains(s)) ||
                (t.Area  != null && t.Area.ToLower().Contains(s)));
        }

        if (branchId.HasValue)
        {
            query = query.Where(t => t.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(t => t.Status == status);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(t => t.TableNumber);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
