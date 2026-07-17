using AutoMapper;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Expense;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class ExpenseService : IExpenseService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ExpenseService> _logger;

    public ExpenseService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<ExpenseService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ExpenseDto?> GetByIdAsync(int id)
    {
        var expense = await _unitOfWork.Expenses.GetByIdWithDetailsAsync(id);
        return expense == null ? null : _mapper.Map<ExpenseDto>(expense);
    }

    public async Task<PagedResult<ExpenseDto>> GetPagedAsync(ExpenseFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Expenses.GetPagedAsync(
            filter.BranchId, filter.ExpenseCategoryId, filter.Status,
            filter.DateFrom, filter.DateTo,
            filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<ExpenseDto>
        {
            Items = _mapper.Map<List<ExpenseDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<ExpenseDto> CreateAsync(CreateExpenseDto dto, int createdByUserId)
    {
        ValidateRecurrence(dto.IsRecurring, dto.RecurrenceFrequency);

        var expense = new Expense
        {
            ExpenseCategoryId   = dto.ExpenseCategoryId,
            BranchId            = dto.BranchId,
            Amount              = dto.Amount,
            Description         = dto.Description,
            ExpenseDate         = dto.ExpenseDate,
            Status              = ExpenseStatus.PENDING.ToString(),
            IsRecurring         = dto.IsRecurring,
            RecurrenceFrequency = dto.IsRecurring ? dto.RecurrenceFrequency : null,
            NextRecurrenceDate  = dto.IsRecurring
                ? ComputeNextRecurrenceDate(dto.ExpenseDate, dto.RecurrenceFrequency!)
                : null,
            CreatedByUserId     = createdByUserId,
            CreatedAt           = DateTime.UtcNow,
            UpdatedAt           = DateTime.UtcNow,
            IsDeleted           = false
        };

        await _unitOfWork.Expenses.AddAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense created: {Id} amount {Amount}", expense.Id, expense.Amount);

        return await LoadDtoAsync(expense.Id);
    }

    public async Task<ExpenseDto> UpdateAsync(int id, UpdateExpenseDto dto)
    {
        ValidateRecurrence(dto.IsRecurring, dto.RecurrenceFrequency);

        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        if (expense == null)
        {
            throw new KeyNotFoundException($"Expense with ID {id} not found");
        }

        if (expense.Status != ExpenseStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending expenses can be edited");
        }

        expense.ExpenseCategoryId   = dto.ExpenseCategoryId;
        expense.BranchId            = dto.BranchId;
        expense.Amount              = dto.Amount;
        expense.Description         = dto.Description;
        expense.ExpenseDate         = dto.ExpenseDate;
        expense.IsRecurring         = dto.IsRecurring;
        expense.RecurrenceFrequency = dto.IsRecurring ? dto.RecurrenceFrequency : null;
        expense.NextRecurrenceDate  = dto.IsRecurring
            ? ComputeNextRecurrenceDate(dto.ExpenseDate, dto.RecurrenceFrequency!)
            : null;
        expense.UpdatedAt           = DateTime.UtcNow;

        await _unitOfWork.Expenses.UpdateAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense updated: {Id}", id);

        return await LoadDtoAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        if (expense == null) return false;

        expense.IsDeleted = true;
        expense.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Expenses.UpdateAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense deleted: {Id}", id);

        return true;
    }

    public async Task<ExpenseDto> ApproveAsync(int id, int approverUserId)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        if (expense == null)
        {
            throw new KeyNotFoundException($"Expense with ID {id} not found");
        }

        if (expense.Status != ExpenseStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending expenses can be approved");
        }

        expense.Status           = ExpenseStatus.APPROVED.ToString();
        expense.ApprovedByUserId = approverUserId;
        expense.ApprovedAt       = DateTime.UtcNow;
        expense.UpdatedAt        = DateTime.UtcNow;

        await _unitOfWork.Expenses.UpdateAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense {Id} approved by user {ApproverUserId}", id, approverUserId);

        return await LoadDtoAsync(id);
    }

    public async Task<ExpenseDto> RejectAsync(int id, int approverUserId)
    {
        var expense = await _unitOfWork.Expenses.GetByIdAsync(id);
        if (expense == null)
        {
            throw new KeyNotFoundException($"Expense with ID {id} not found");
        }

        if (expense.Status != ExpenseStatus.PENDING.ToString())
        {
            throw new InvalidOperationException("Only pending expenses can be rejected");
        }

        expense.Status           = ExpenseStatus.REJECTED.ToString();
        expense.ApprovedByUserId = approverUserId;
        expense.ApprovedAt       = DateTime.UtcNow;
        expense.UpdatedAt        = DateTime.UtcNow;

        await _unitOfWork.Expenses.UpdateAsync(expense);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense {Id} rejected by user {ApproverUserId}", id, approverUserId);

        return await LoadDtoAsync(id);
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private static void ValidateRecurrence(bool isRecurring, string? recurrenceFrequency)
    {
        if (!isRecurring) return;

        if (string.IsNullOrWhiteSpace(recurrenceFrequency) ||
            !Enum.TryParse<RecurrenceFrequency>(recurrenceFrequency, out _))
        {
            throw new InvalidOperationException("A valid recurrence frequency (WEEKLY, MONTHLY, YEARLY) is required when IsRecurring is true");
        }
    }

    /// <summary>WEEKLY=+7 days, MONTHLY=+1 month, YEARLY=+1 year — mirrors the spec's recurrence math,
    /// reused identically by RecurringExpenseJob when it advances the template's NextRecurrenceDate.</summary>
    public static DateTime ComputeNextRecurrenceDate(DateTime fromDate, string recurrenceFrequency)
    {
        return recurrenceFrequency switch
        {
            nameof(RecurrenceFrequency.WEEKLY)  => fromDate.AddDays(7),
            nameof(RecurrenceFrequency.MONTHLY) => fromDate.AddMonths(1),
            nameof(RecurrenceFrequency.YEARLY)  => fromDate.AddYears(1),
            _ => throw new InvalidOperationException($"Unknown recurrence frequency: {recurrenceFrequency}")
        };
    }

    private async Task<ExpenseDto> LoadDtoAsync(int id)
    {
        var reloaded = await _unitOfWork.Expenses.GetByIdWithDetailsAsync(id);
        return _mapper.Map<ExpenseDto>(reloaded!);
    }
}
