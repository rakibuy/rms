using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IAddonRepository : IRepository<Addon>
{
    Task<Addon?> GetByNameAsync(string name);
    Task<(IEnumerable<Addon> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
