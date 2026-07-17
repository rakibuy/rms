using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class StockTransferRepository : Repository<StockTransfer>, IStockTransferRepository
{
    public StockTransferRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<StockTransfer> DetailsQuery() =>
        _dbSet
            .Include(t => t.FromBranch)
            .Include(t => t.ToBranch)
            .Include(t => t.FromRawMaterial)
            .Include(t => t.RequestedByUser)
            .Include(t => t.ApprovedByUser);

    public async Task<StockTransfer?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<(IEnumerable<StockTransfer> Items, int TotalCount)> GetPagedAsync(
        int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = DetailsQuery().AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(t => t.FromBranchId == branchId.Value || t.ToBranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(t => t.Status == status);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(t => t.CreatedAt);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
