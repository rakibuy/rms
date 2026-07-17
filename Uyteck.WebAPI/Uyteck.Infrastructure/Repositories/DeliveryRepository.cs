// ============================================
// DeliveryRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class DeliveryRepository : Repository<Delivery>, IDeliveryRepository
{
    public DeliveryRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Delivery> DetailsQuery() =>
        _dbSet
            .Include(d => d.Order)
            .Include(d => d.DeliveryPerson);

    public async Task<Delivery?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<Delivery?> GetByOrderIdAsync(int orderId)
    {
        return await DetailsQuery().FirstOrDefaultAsync(d => d.OrderId == orderId);
    }

    public async Task<(IEnumerable<Delivery> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(d => d.Order)
            .Include(d => d.DeliveryPerson)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(d =>
                d.Order.OrderNumber.ToLower().Contains(s) ||
                d.DeliveryAddress.ToLower().Contains(s) ||
                (d.DeliveryPerson != null && d.DeliveryPerson.Name.ToLower().Contains(s)));
        }

        if (branchId.HasValue)
        {
            query = query.Where(d => d.Order.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(d => d.Status == status);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(d => d.CreatedAt);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }
}
