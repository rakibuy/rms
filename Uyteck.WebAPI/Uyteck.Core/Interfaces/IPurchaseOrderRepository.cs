using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IPurchaseOrderRepository : IRepository<PurchaseOrder>
{
    Task<PurchaseOrder?> GetByIdWithDetailsAsync(int id);

    Task<(IEnumerable<PurchaseOrder> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, int? supplierId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    Task<int> GetNextPurchaseOrderSequenceAsync();

    Task<List<PurchaseOrder>> GetBySupplierAsync(int supplierId);
}
