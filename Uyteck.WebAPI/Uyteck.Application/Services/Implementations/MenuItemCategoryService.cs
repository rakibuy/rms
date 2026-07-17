using AutoMapper;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItemCategory;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

public class MenuItemCategoryService : IMenuItemCategoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuItemCategoryService> _logger;

    public MenuItemCategoryService(IUnitOfWork unitOfWork, IMapper mapper, ILogger<MenuItemCategoryService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<MenuItemCategoryDto?> GetByIdAsync(int id)
    {
        var category = await _unitOfWork.MenuItemCategories.GetByIdWithBranchAsync(id);
        return category == null ? null : _mapper.Map<MenuItemCategoryDto>(category);
    }

    public async Task<PagedResult<MenuItemCategoryDto>> GetPagedAsync(MenuItemCategoryFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.MenuItemCategories.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<MenuItemCategoryDto>
        {
            Items = _mapper.Map<List<MenuItemCategoryDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<List<MenuItemCategoryDto>> GetAllWithoutPaginationAsync()
    {
        var categories = await _unitOfWork.MenuItemCategories.GetAllAsync();
        var active = categories.Where(c => c.IsDeleted == false)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToList();
        return _mapper.Map<List<MenuItemCategoryDto>>(active);
    }

    public async Task<MenuItemCategoryDto> CreateAsync(CreateMenuItemCategoryDto dto)
    {
        var existing = await _unitOfWork.MenuItemCategories.GetByNameAsync(dto.Name);
        if (existing != null)
        {
            throw new InvalidOperationException("A menu category with this name already exists");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }

        var category = _mapper.Map<MenuItemCategory>(dto);
        category.CreatedAt = DateTime.UtcNow;
        category.UpdatedAt = DateTime.UtcNow;
        category.IsDeleted = false;

        await _unitOfWork.MenuItemCategories.AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item category created: {Name}", category.Name);

        var created = await _unitOfWork.MenuItemCategories.GetByIdWithBranchAsync(category.Id);
        return _mapper.Map<MenuItemCategoryDto>(created);
    }

    public async Task<MenuItemCategoryDto> UpdateAsync(int id, CreateMenuItemCategoryDto dto)
    {
        var category = await _unitOfWork.MenuItemCategories.GetByIdAsync(id);
        if (category == null)
        {
            throw new KeyNotFoundException($"Menu item category with ID {id} not found");
        }

        var existing = await _unitOfWork.MenuItemCategories.GetByNameAsync(dto.Name);
        if (existing != null && existing.Id != id)
        {
            throw new InvalidOperationException("A menu category with this name already exists");
        }

        if (dto.BranchId.HasValue)
        {
            var branch = await _unitOfWork.Branches.GetByIdAsync(dto.BranchId.Value);
            if (branch == null)
            {
                throw new InvalidOperationException("Selected branch was not found");
            }
        }

        category.Name         = dto.Name;
        category.Description  = dto.Description;
        category.DisplayOrder = dto.DisplayOrder;
        category.IsActive     = dto.IsActive;
        category.BranchId     = dto.BranchId;
        category.UpdatedAt    = DateTime.UtcNow;

        await _unitOfWork.MenuItemCategories.UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item category updated: {Id}", id);

        var updated = await _unitOfWork.MenuItemCategories.GetByIdWithBranchAsync(id);
        return _mapper.Map<MenuItemCategoryDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await _unitOfWork.MenuItemCategories.GetByIdAsync(id);
        if (category == null) return false;

        category.IsDeleted = true;
        category.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.MenuItemCategories.UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu item category deleted: {Id}", id);

        return true;
    }
}
