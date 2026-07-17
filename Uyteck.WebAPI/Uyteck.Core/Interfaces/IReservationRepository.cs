using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IReservationRepository : IRepository<Reservation>
{
    Task<Reservation?> GetByIdWithDetailsAsync(int id);
    Task<(IEnumerable<Reservation> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize);
}
