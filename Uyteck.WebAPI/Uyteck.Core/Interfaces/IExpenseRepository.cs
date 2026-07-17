using Uyteck.Core.Entities;

namespace Uyteck.Core.Interfaces;

public interface IExpenseRepository : IRepository<Expense>
{
    Task<Expense?> GetByIdWithDetailsAsync(int id);

    Task<(IEnumerable<Expense> Items, int TotalCount)> GetPagedAsync(
        int? branchId, int? expenseCategoryId, string? status,
        DateTime? dateFrom, DateTime? dateTo,
        string? sortField, int sortOrder, int pageNumber, int pageSize);

    /// <summary>Template expenses due to auto-clone today (IsRecurring = true AND NextRecurrenceDate &lt;= today).</summary>
    Task<List<Expense>> GetDueRecurringAsync(DateTime asOfUtc);
}
