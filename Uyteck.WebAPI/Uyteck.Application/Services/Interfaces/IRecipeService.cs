using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Recipe;

namespace Uyteck.Application.Services.Interfaces;

public interface IRecipeService
{
    Task<RecipeDto?> GetByIdAsync(int id);
    Task<RecipeDto?> GetByMenuItemIdAsync(int menuItemId);
    Task<PagedResult<RecipeDto>> GetPagedAsync(RecipeFilterDto filter);
    Task<RecipeDto> CreateAsync(CreateRecipeDto dto);

    /// <summary>Replace-all-on-update for ingredients — mirrors MenuItemService's variant handling.</summary>
    Task<RecipeDto> UpdateAsync(int id, CreateRecipeDto dto);

    Task<bool> DeleteAsync(int id);

    /// <summary>FoodCost = sum(RecipeIngredient.Quantity * RawMaterial.CostPerUnit), alongside MenuItem.Price.</summary>
    Task<FoodCostDto> GetFoodCostAsync(int menuItemId);
}
