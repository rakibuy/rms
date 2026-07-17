using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Expense;

namespace Uyteck.Application.Services.Interfaces;

public interface IExpenseService
{
    Task<ExpenseDto?> GetByIdAsync(int id);
    Task<PagedResult<ExpenseDto>> GetPagedAsync(ExpenseFilterDto filter);
    Task<ExpenseDto> CreateAsync(CreateExpenseDto dto, int createdByUserId);
    Task<ExpenseDto> UpdateAsync(int id, UpdateExpenseDto dto);
    Task<bool> DeleteAsync(int id);
    Task<ExpenseDto> ApproveAsync(int id, int approverUserId);
    Task<ExpenseDto> RejectAsync(int id, int approverUserId);
}
