using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IMenuItemCategoryRepository : IRepository<MenuItemCategory>
{
    Task<MenuItemCategory?> GetByNameAsync(string name);
    Task<MenuItemCategory?> GetByIdWithBranchAsync(int id);
    Task<(IEnumerable<MenuItemCategory> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
