// ============================================
// ExpenseRepository.cs
// ============================================
using Uyteck.Application.Extensions;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Uyteck.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Infrastructure.Repositories;

public class ExpenseRepository : Repository<Expense>, IExpenseRepository
{
    public ExpenseRepository(ApplicationDbContext context) : base(context) { }

    private IQueryable<Expense> DetailsQuery() =>
        _dbSet
            .Include(e => e.ExpenseCategory)
            .Include(e => e.Branch)
            .Include(e => e.ApprovedByUser)
            .Include(e => e.CreatedByUser);

    public async Task<Expense?> GetByIdWithDetailsAsync(int id)
    {
        return await DetailsQuery().FirstOrDefaultAsync(e => e.Id == id && e.IsDeleted == false);
    }

    public async Task<(IEnumerable<Expense> Items, int TotalCount)> GetPagedAsync(
        int? branchId, int? expenseCategoryId, string? status,
        DateTime? dateFrom, DateTime? dateTo,
        string? sortField, int sortOrder, int pageNumber, int pageSize)
    {
        var query = DetailsQuery().Where(e => e.IsDeleted == false).AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(e => e.BranchId == branchId.Value);
        }

        if (expenseCategoryId.HasValue)
        {
            query = query.Where(e => e.ExpenseCategoryId == expenseCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(e => e.Status == status);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(e => e.ExpenseDate >= dateFrom.Value);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(e => e.ExpenseDate <= dateTo.Value);
        }

        query = !string.IsNullOrWhiteSpace(sortField)
            ? query.ApplyDynamicSort(sortField, sortOrder < 0)
            : query.OrderByDescending(e => e.ExpenseDate);

        var paged = await query.ToPagedResultAsync(pageNumber, pageSize);
        return (paged.Items, paged.TotalCount);
    }

    public async Task<List<Expense>> GetDueRecurringAsync(DateTime asOfUtc)
    {
        return await _dbSet
            .Where(e => e.IsDeleted == false
                        && e.IsRecurring
                        && e.NextRecurrenceDate != null
                        && e.NextRecurrenceDate <= asOfUtc)
            .ToListAsync();
    }
}
