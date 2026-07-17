// ============================================
// ReservationRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class ReservationRepository : Repository<Reservation>, IReservationRepository
{
    public ReservationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Reservation?> GetByIdWithDetailsAsync(int id)
    {
        return await _dbSet
            .Include(r => r.Branch)
            .Include(r => r.Table)
            .FirstOrDefaultAsync(r => r.Id == id && r.IsDeleted == false);
    }

    public async Task<(IEnumerable<Reservation> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(r => r.Branch)
            .Include(r => r.Table)
            .Where(r => r.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(r =>
                r.CustomerName.ToLower().Contains(s) ||
                r.Phone.ToLower().Contains(s));
        }

        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status == status);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(r => r.ReservationDateTime);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
