using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IDeliveryPersonRepository : IRepository<DeliveryPerson>
{
    Task<DeliveryPerson?> GetByIdWithBranchAsync(int id);

    Task<(IEnumerable<DeliveryPerson> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    Task<List<DeliveryPerson>> GetAvailableAsync(int branchId);
}
