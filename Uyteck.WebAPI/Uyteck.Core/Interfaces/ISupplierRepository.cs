using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface ISupplierRepository : IRepository<Supplier>
{
    Task<(IEnumerable<Supplier> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
