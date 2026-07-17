using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IRawMaterialRepository : IRepository<RawMaterial>
{
    Task<RawMaterial?> GetByIdWithBranchAsync(int id);

    Task<(IEnumerable<RawMaterial> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    Task<List<RawMaterial>> GetLowStockAsync(int? branchId);

    Task<List<StockMovement>> GetExpiringPurchaseBatchesAsync(int? branchId, DateTime fromUtc, DateTime toUtc);
}
