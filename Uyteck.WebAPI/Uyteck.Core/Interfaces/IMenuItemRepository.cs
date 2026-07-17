using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IMenuItemRepository : IRepository<MenuItem>
{
    Task<MenuItem?> GetByNameAsync(string name);
    Task<MenuItem?> GetByIdWithDetailsAsync(int id);
    Task<(IEnumerable<MenuItem> Items, int TotalCount)> GetPagedAsync(
        string? search, int? categoryId, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize);
}
