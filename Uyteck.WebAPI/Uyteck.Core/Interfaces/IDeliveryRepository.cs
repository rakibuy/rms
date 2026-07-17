using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IDeliveryRepository : IRepository<Delivery>
{
    Task<Delivery?> GetByIdWithDetailsAsync(int id);

    Task<Delivery?> GetByOrderIdAsync(int orderId);

    Task<(IEnumerable<Delivery> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize);
}
