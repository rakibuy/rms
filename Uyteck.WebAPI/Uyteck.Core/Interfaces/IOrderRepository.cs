using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetByIdWithDetailsAsync(int id);

    Task<(IEnumerable<Order> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status, string? paymentStatus, string? orderType,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    /// <summary>All order items across orders in the given statuses for a branch — feeds the KDS board.</summary>
    Task<List<OrderItem>> GetKitchenQueueAsync(int branchId, string[] orderStatuses);

    Task<int> GetNextOrderSequenceAsync();
}
