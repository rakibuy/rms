using Uyteck.Application.DTOs.ExpenseCategory;

namespace Uyteck.Application.Services.Interfaces;

public interface IExpenseCategoryService
{
    Task<ExpenseCategoryDto?> GetByIdAsync(int id);
    Task<List<ExpenseCategoryDto>> GetAllAsync();
    Task<ExpenseCategoryDto> CreateAsync(CreateExpenseCategoryDto dto);
    Task<ExpenseCategoryDto> UpdateAsync(int id, CreateExpenseCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}
