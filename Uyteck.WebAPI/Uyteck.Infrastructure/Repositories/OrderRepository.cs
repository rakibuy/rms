// ============================================
// OrderRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Order> DetailsQuery() =>
        _dbSet
            .Include(o => o.Branch)
            .Include(o => o.Table)
            .Include(o => o.Customer)
            .Include(o => o.CreatedByUser)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItem)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.MenuItemVariant)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.OrderItemAddons).ThenInclude(a => a.Addon);

    public async Task<Order?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(o => o.Id == id && o.IsDeleted == false);
    }

    public async Task<(IEnumerable<Order> Items, int TotalCount)> GetPagedAsync(
        string? search, int? branchId, string? status, string? paymentStatus, string? orderType,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = _dbSet
            .Include(o => o.Branch)
            .Include(o => o.Table)
            .Include(o => o.Customer)
            .Where(o => o.IsDeleted == false)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(s) ||
                (o.CustomerName != null && o.CustomerName.ToLower().Contains(s)) ||
                (o.CustomerPhone != null && o.CustomerPhone.ToLower().Contains(s)));
        }

        if (branchId.HasValue)
        {
            query = query.Where(o => o.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(paymentStatus))
        {
            query = query.Where(o => o.PaymentStatus == paymentStatus);
        }

        if (!string.IsNullOrWhiteSpace(orderType))
        {
            query = query.Where(o => o.OrderType == orderType);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(o => o.CreatedAt);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<List<OrderItem>> GetKitchenQueueAsync(int branchId, string[] orderStatuses)
    {
        return await _context.Set<OrderItem>()
            .Include(oi => oi.Order)
            .Include(oi => oi.MenuItem)
            .Include(oi => oi.MenuItemVariant)
            .Include(oi => oi.OrderItemAddons).ThenInclude(a => a.Addon)
            .Where(oi => oi.Order.BranchId == branchId
                      && oi.Order.IsDeleted == false
                      && orderStatuses.Contains(oi.Order.Status))
            .OrderBy(oi => oi.Order.CreatedAt)
            .ThenBy(oi => oi.Id)
            .ToListAsync();
    }

    public async Task<int> GetNextOrderSequenceAsync()
    {
        // IgnoreQueryFilters so cancelled/soft-deleted orders still count toward the running sequence
        // (keeps order numbers monotonic and never reused).
        var count = await _dbSet.IgnoreQueryFilters().CountAsync();
        return count + 1;
    }
}
