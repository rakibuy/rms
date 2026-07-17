using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Daily Hangfire recurring job (registered in Program.cs, mirrors BirthdayRewardJob's
/// RecurringJob.AddOrUpdate call). For every recurring "template" Expense whose NextRecurrenceDate has
/// arrived, clones a brand-new PENDING Expense for today (the clone itself is NOT recurring — only the
/// original template keeps recurring) and advances the template's own NextRecurrenceDate.</summary>
public class RecurringExpenseJob : IRecurringExpenseJob
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly ILogger<RecurringExpenseJob> _logger;

    public RecurringExpenseJob(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        ILogger<RecurringExpenseJob> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        var db = _dbContextAccessor.GetDbContext();
        var today = DateTime.UtcNow.Date;

        var dueTemplates = await _unitOfWork.Expenses.GetDueRecurringAsync(today);

        if (dueTemplates.Count == 0)
        {
            _logger.LogInformation("Recurring expense job: no recurring expenses are due today.");
            return;
        }

        int cloned = 0;

        foreach (var template in dueTemplates)
        {
            var clone = new Expense
            {
                ExpenseCategoryId   = template.ExpenseCategoryId,
                BranchId            = template.BranchId,
                Amount              = template.Amount,
                Description         = template.Description,
                ExpenseDate         = today,
                Status              = ExpenseStatus.PENDING.ToString(),
                IsRecurring         = false,
                RecurrenceFrequency = null,
                NextRecurrenceDate  = null,
                CreatedByUserId     = template.CreatedByUserId,
                CreatedAt           = DateTime.UtcNow,
                UpdatedAt           = DateTime.UtcNow,
                IsDeleted           = false
            };

            db.Set<Expense>().Add(clone);

            // Advance the template's own next recurrence date so it isn't re-cloned tomorrow.
            template.NextRecurrenceDate = ExpenseService.ComputeNextRecurrenceDate(
                template.NextRecurrenceDate!.Value, template.RecurrenceFrequency!);
            template.UpdatedAt = DateTime.UtcNow;

            cloned++;
        }

        await db.SaveChangesAsync();

        _logger.LogInformation("Recurring expense job: cloned {Count} expense(s) from recurring templates.", cloned);
    }
}
