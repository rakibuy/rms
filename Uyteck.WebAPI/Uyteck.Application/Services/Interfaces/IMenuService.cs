using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.DTOs.Common;

namespace Uyteck.Application.Services.Interfaces;

public interface IMenuService
{
    Task<MenuDto?> GetByIdAsync(int id);
    Task<PagedResult<MenuDto>> GetAllAsync(int pageNumber = 1, int pageSize = 10);
    Task<List<MenuDto>> GetAllWithoutPaginationAsync();
    Task<List<MenuDto>> GetMenuHierarchyAsync();
    Task<List<MenuDto>> GetUserAuthorizedMenusAsync(int userId);
    Task<MenuDto> CreateAsync(CreateMenuDto dto);
    Task<MenuDto> UpdateAsync(int id, UpdateMenuDto dto);
    Task<bool> DeleteAsync(int id);
}