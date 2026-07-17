// ============================================
// PurchaseOrderRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class PurchaseOrderRepository : Repository<PurchaseOrder>, IPurchaseOrderRepository
{
    public PurchaseOrderRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<PurchaseOrder> DetailsQuery() =>
        _dbSet
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Include(p => p.CreatedByUser)
            .Include(p => p.Items).ThenInclude(i => i.RawMaterial);

    public async Task<PurchaseOrder?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(p => p.Id == id && p.IsDeleted == false);
    }

    public async Task<(IEnumerable<PurchaseOrder> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, int? supplierId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(p => p.Supplier)
            .Include(p => p.Branch)
            .Where(p => p.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(p =>
                p.PurchaseOrderNumber.ToLower().Contains(s) ||
                p.Supplier.CompanyName.ToLower().Contains(s));
        }

        if (branchId.HasValue)
        {
            query = query.Where(p => p.BranchId == branchId.Value);
        }

        if (supplierId.HasValue)
        {
            query = query.Where(p => p.SupplierId == supplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status == status);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(p => p.CreatedAt);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<int> GetNextPurchaseOrderSequenceAsync()
    {
        // IgnoreQueryFilters so cancelled/soft-deleted purchase orders still count toward the running
        // sequence (keeps numbers monotonic and never reused) — mirrors Order.OrderNumber generation.
        var count = await _dbSet.IgnoreQueryFilters().CountAsync();
        return count + 1;
    }

    public async Task<List<PurchaseOrder>> GetBySupplierAsync(int supplierId)
    {
        return await _dbSet
            .Where(p => p.SupplierId == supplierId && p.IsDeleted == false)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }
}
