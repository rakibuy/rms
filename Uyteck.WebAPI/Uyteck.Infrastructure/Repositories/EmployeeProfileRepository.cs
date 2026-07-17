// ============================================
// EmployeeProfileRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class EmployeeProfileRepository : Repository<EmployeeProfile>, IEmployeeProfileRepository
{
    public EmployeeProfileRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<EmployeeProfile> DetailsQuery() =>
        _dbSet
            .Include(e => e.User)
            .Include(e => e.Branch);

    public async Task<EmployeeProfile?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(e => e.Id == id && e.IsDeleted == false);
    }

    public async Task<EmployeeProfile?> GetByUserIdAsync(int userId)
    {
        return await DetailsQuery().FirstOrDefaultAsync(e => e.UserId == userId && e.IsDeleted == false);
    }

    public async Task<(IEnumerable<EmployeeProfile> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = DetailsQuery()
            .Where(e => e.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(e =>
                e.EmployeeCode.ToLower().Contains(s) ||
                e.Designation.ToLower().Contains(s) ||
                (e.User.FirstName != null && e.User.FirstName.ToLower().Contains(s)) ||
                (e.User.LastName != null && e.User.LastName.ToLower().Contains(s)) ||
                e.User.Username.ToLower().Contains(s));
        }

        if (branchId.HasValue)
        {
            query = query.Where(e => e.BranchId == branchId.Value);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(e => e.CreatedAt);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<int> GetNextEmployeeSequenceAsync()
    {
        // IgnoreQueryFilters so soft-deleted profiles still count toward the running sequence
        // (keeps codes monotonic and never reused) — mirrors Order.OrderNumber generation.
        var count = await _dbSet.IgnoreQueryFilters().CountAsync();
        return count + 1;
    }

    public async Task<List<EmployeeProfile>> GetActiveAsync(int? branchId)
    {
        var query = _dbSet.Where(e => e.IsDeleted == false && e.IsActive);

        if (branchId.HasValue)
        {
            query = query.Where(e => e.BranchId == branchId.Value);
        }

        return await query.ToListAsync();
    }
}
