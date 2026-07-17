using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface ICustomerRepository : IRepository<Customer>
{
    Task<Customer?> GetByPhoneAsync(string phone);
    Task<Customer?> GetByIdWithDetailsAsync(int id);

    Task<(IEnumerable<Customer> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
