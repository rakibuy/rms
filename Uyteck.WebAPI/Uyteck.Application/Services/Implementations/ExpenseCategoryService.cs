using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.ExpenseCategory;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Simple lookup CRUD — mirrors MembershipLevelService, but uses the generic
/// IUnitOfWork.Repository&lt;ExpenseCategory&gt;() since no bespoke queries are needed.</summary>
public class ExpenseCategoryService : IExpenseCategoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<ExpenseCategoryService> _logger;

    public ExpenseCategoryService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<ExpenseCategoryService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ExpenseCategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(id);
        return category == null ? null : _mapper.Map<ExpenseCategoryDto>(category);
    }

    public async Task<List<ExpenseCategoryDto>> GetAllAsync()
    {
        var categories = await _unitOfWork.Repository<ExpenseCategory>()
            .Query()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return _mapper.Map<List<ExpenseCategoryDto>>(categories);
    }

    public async Task<ExpenseCategoryDto> CreateAsync(CreateExpenseCategoryDto dto)
    {
        var existing = await _unitOfWork.Repository<ExpenseCategory>()
            .FirstOrDefaultAsync(c => c.Name == dto.Name);
        if (existing != null)
        {
            throw new InvalidOperationException("An expense category with this name already exists");
        }

        var category = _mapper.Map<ExpenseCategory>(dto);
        category.CreatedAt = DateTime.UtcNow;
        category.UpdatedAt = DateTime.UtcNow;
        category.IsDeleted = false;

        await _unitOfWork.Repository<ExpenseCategory>().AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense category created: {Name}", category.Name);

        return _mapper.Map<ExpenseCategoryDto>(category);
    }

    public async Task<ExpenseCategoryDto> UpdateAsync(int id, CreateExpenseCategoryDto dto)
    {
        var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(id);
        if (category == null)
        {
            throw new KeyNotFoundException($"Expense category with ID {id} not found");
        }

        var existing = await _unitOfWork.Repository<ExpenseCategory>()
            .FirstOrDefaultAsync(c => c.Name == dto.Name);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("An expense category with this name already exists");
        }

        category.Name        = dto.Name;
        category.Description = dto.Description;
        category.IsActive    = dto.IsActive;
        category.UpdatedAt   = DateTime.UtcNow;

        await _unitOfWork.Repository<ExpenseCategory>().UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense category updated: {Id}", id);

        return _mapper.Map<ExpenseCategoryDto>(category);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _unitOfWork.Repository<ExpenseCategory>().GetByIdAsync(id);
        if (category == null) return false;

        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<ExpenseCategory>().UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Expense category deleted: {Id}", id);

        return true;
    }
}
