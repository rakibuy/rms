using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItem;

namespace Uyteck.Application.Services.Interfaces;

public interface IMenuItemService
{
    Task<MenuItemDto?> GetByIdAsync(int id);
    Task<PagedResult<MenuItemDto>> GetPagedAsync(MenuItemFilterDto filter);
    Task<List<MenuItemDto>> GetAllWithoutPaginationAsync();
    Task<MenuItemDto> CreateAsync(CreateMenuItemDto dto);
    Task<MenuItemDto> UpdateAsync(int id, CreateMenuItemDto dto);
    Task<bool> DeleteAsync(int id);
}
