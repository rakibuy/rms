using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IBranchRepository : IRepository<Branch>
{
    Task<Branch?> GetByNameAsync(string name);
    Task<Branch?> GetByCodeAsync(string code);
    Task<Branch?> GetByIdWithManagerAsync(int id);
    Task<(IEnumerable<Branch> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
