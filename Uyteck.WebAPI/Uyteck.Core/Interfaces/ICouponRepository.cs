using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface ICouponRepository : IRepository<Coupon>
{
    Task<Coupon?> GetByCodeAsync(string code);
    Task<Coupon?> GetByIdWithBranchAsync(int id);

    Task<(IEnumerable<Coupon> Items, int TotalCount)> GetPagedAsync(
        string? search, string? sortField, int sortOrder, int pageNumber, int pageSize);
}
