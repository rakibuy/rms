using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IEmployeeProfileRepository : IRepository<EmployeeProfile>
{
    Task<EmployeeProfile?> GetByIdWithDetailsAsync(int id);

    Task<EmployeeProfile?> GetByUserIdAsync(int userId);

    Task<(IEnumerable<EmployeeProfile> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    Task<int> GetNextEmployeeSequenceAsync();

    Task<List<EmployeeProfile>> GetActiveAsync(int? branchId);
}
