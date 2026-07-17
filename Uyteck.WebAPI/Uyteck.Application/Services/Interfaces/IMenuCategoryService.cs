using Uyteck.Application.DTOs.Menu;

namespace Uyteck.Application.Services.Interfaces;

public interface IMenuCategoryService
{
    Task<List<MenuCategoryDto>> GetAllAsync();
    Task<MenuCategoryDto?> GetByIdAsync(int id);
    Task<MenuCategoryDto> CreateAsync(CreateMenuCategoryDto dto);
    Task<MenuCategoryDto?> UpdateAsync(int id, UpdateMenuCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}
