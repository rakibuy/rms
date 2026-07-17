using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItemCategory;

namespace Uyteck.Application.Services.Interfaces;

public interface IMenuItemCategoryService
{
    Task<MenuItemCategoryDto?> GetByIdAsync(int id);
    Task<PagedResult<MenuItemCategoryDto>> GetPagedAsync(MenuItemCategoryFilterDto filter);
    Task<List<MenuItemCategoryDto>> GetAllWithoutPaginationAsync();
    Task<MenuItemCategoryDto> CreateAsync(CreateMenuItemCategoryDto dto);
    Task<MenuItemCategoryDto> UpdateAsync(int id, CreateMenuItemCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}
