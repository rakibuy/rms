using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IRecipeRepository : IRepository<Recipe>
{
    Task<Recipe?> GetByIdWithDetailsAsync(int id);

    Task<Recipe?> GetByMenuItemIdAsync(int menuItemId);

    Task<(IEnumerable<Recipe> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
