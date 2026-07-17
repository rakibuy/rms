using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class MenuCategoryService : IMenuCategoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<MenuCategoryService> _logger;

    public MenuCategoryService(IUnitOfWork unitOfWork, ILogger<MenuCategoryService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<List<MenuCategoryDto>> GetAllAsync()
    {
        var categories = await _unitOfWork.Repository<MenuCategory>().GetAllAsync();
        var menuCounts = await GetMenuCountsAsync();

        return categories
            .Where(c => c.IsDeleted == false)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => MapToDto(c, menuCounts.GetValueOrDefault(c.Id, 0)))
            .ToList();
    }

    public async Task<MenuCategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.Repository<MenuCategory>().GetByIdAsync(id);
        if (category == null || category.IsDeleted == true) return null;
        var menuCounts = await GetMenuCountsAsync();
        return MapToDto(category, menuCounts.GetValueOrDefault(id, 0));
    }

    public async Task<MenuCategoryDto> CreateAsync(CreateMenuCategoryDto dto)
    {
        var category = new MenuCategory
        {
            Name        = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Icon        = dto.Icon?.Trim(),
            DisplayOrder = dto.DisplayOrder,
            IsActive    = true,
            IsDeleted   = false,
            CreatedAt   = DateTime.UtcNow,
            UpdatedAt   = DateTime.UtcNow
        };

        await _unitOfWork.Repository<MenuCategory>().AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("MenuCategory created: {Name}", category.Name);
        return MapToDto(category, 0);
    }

    public async Task<MenuCategoryDto?> UpdateAsync(int id, UpdateMenuCategoryDto dto)
    {
        var category = await _unitOfWork.Repository<MenuCategory>().GetByIdAsync(id);
        if (category == null || category.IsDeleted == true) return null;

        category.Name        = dto.Name.Trim();
        category.Description = dto.Description?.Trim();
        category.Icon        = dto.Icon?.Trim();
        category.DisplayOrder = dto.DisplayOrder;
        category.IsActive    = dto.IsActive;
        category.UpdatedAt   = DateTime.UtcNow;

        await _unitOfWork.Repository<MenuCategory>().UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("MenuCategory updated: {Id}", id);
        var menuCounts = await GetMenuCountsAsync();
        return MapToDto(category, menuCounts.GetValueOrDefault(id, 0));
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _unitOfWork.Repository<MenuCategory>().GetByIdAsync(id);
        if (category == null || category.IsDeleted == true) return false;

        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Repository<MenuCategory>().UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("MenuCategory deleted: {Id}", id);
        return true;
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<Dictionary<int, int>> GetMenuCountsAsync()
    {
        var menus = await _unitOfWork.Menus.GetAllAsync();
        return menus
            .Where(m => m.CategoryId.HasValue && m.IsDeleted == false)
            .GroupBy(m => m.CategoryId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    private static MenuCategoryDto MapToDto(MenuCategory c, int menuCount) => new()
    {
        Id           = c.Id,
        Name         = c.Name,
        Description  = c.Description,
        Icon         = c.Icon,
        DisplayOrder = c.DisplayOrder ?? 0,
        IsActive     = c.IsActive ?? true,
        MenuCount    = menuCount,
        CreatedAt    = c.CreatedAt,
        UpdatedAt    = c.UpdatedAt
    };
}
