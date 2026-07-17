// ============================================
// BranchRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class BranchRepository : Repository<Branch>, IBranchRepository
{
    public BranchRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Branch?> GetByNameAsync(string name)
    {
        return await _dbSet.FirstOrDefaultAsync(b => b.Name == name && b.IsDeleted == false);
    }

    public async Task<Branch?> GetByCodeAsync(string code)
    {
        return await _dbSet.FirstOrDefaultAsync(b => b.Code == code && b.IsDeleted == false);
    }

    public async Task<Branch?> GetByIdWithManagerAsync(int id)
    {
        return await _dbSet
            .Include(b => b.ManagerUser)
            .FirstOrDefaultAsync(b => b.Id == id && b.IsDeleted == false);
    }

    public async Task<(IEnumerable<Branch> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(b => b.ManagerUser)
            .Where(b => b.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(b =>
                b.Name.ToLower().Contains(s) ||
                b.Code.ToLower().Contains(s) ||
                (b.Address != null && b.Address.ToLower().Contains(s)) ||
                (b.Phone   != null && b.Phone.ToLower().Contains(s)) ||
                (b.Email   != null && b.Email.ToLower().Contains(s)));
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(b => b.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
