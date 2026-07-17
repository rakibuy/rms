using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IStockTransferRepository : IRepository<StockTransfer>
{
    Task<StockTransfer?> GetByIdWithDetailsAsync(int id);

    Task<(IEnumerable<StockTransfer> Items, int TotalCount)> GetPagedAsync(
        int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize);
}
