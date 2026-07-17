using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface ITableRepository : IRepository<RestaurantTable>
{
    Task<RestaurantTable?> GetByNumberAsync(string tableNumber, int branchId);
    Task<RestaurantTable?> GetByIdWithDetailsAsync(int id);
    Task<(IEnumerable<RestaurantTable> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize);
}
