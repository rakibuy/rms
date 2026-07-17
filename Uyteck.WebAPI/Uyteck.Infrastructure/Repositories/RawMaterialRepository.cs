// ============================================
// RawMaterialRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class RawMaterialRepository : Repository<RawMaterial>, IRawMaterialRepository
{
    public RawMaterialRepository(ApplicationDbContext context) : base(context) { }

    public async Task<RawMaterial?> GetByIdWithBranchAsync(int id)
    {
        return await _dbSet
            .Include(r => r.Branch)
            .FirstOrDefaultAsync(r => r.Id == id && r.IsDeleted == false);
    }

    public async Task<(IEnumerable<RawMaterial> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(r => r.Branch)
            .Where(r => r.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(s));
        }

        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderBy(r => r.Name);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<List<RawMaterial>> GetLowStockAsync(int? branchId)
    {
        var query = _dbSet.Where(r => r.IsDeleted == false && r.IsActive && r.CurrentStock <= r.ReorderLevel);

        if (branchId.HasValue)
        {
            query = query.Where(r => r.BranchId == branchId.Value);
        }

        return await query.Include(r => r.Branch).OrderBy(r => r.Name).ToListAsync();
    }

    /// <summary>Simplification (accepted scope cut): surfaces PURCHASE batches with an ExpiryDate in the
    /// window regardless of how much of that specific batch has since been consumed — no FIFO batch-depletion
    /// tracking.</summary>
    public async Task<List<StockMovement>> GetExpiringPurchaseBatchesAsync(int? branchId, DateTime fromUtc, DateTime toUtc)
    {
        var query = _context.Set<StockMovement>()
            .Include(m => m.RawMaterial)
            .Where(m => m.MovementType == "PURCHASE"
                     && m.ExpiryDate != null
                     && m.ExpiryDate >= fromUtc
                     && m.ExpiryDate <= toUtc);

        if (branchId.HasValue)
        {
            query = query.Where(m => m.BranchId == branchId.Value);
        }

        return await query.OrderBy(m => m.ExpiryDate).ToListAsync();
    }
}
