using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Recipe;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

public class RecipeService : IRecipeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IMapper _mapper;
    private readonly ILogger<RecipeService> _logger;

    public RecipeService(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        IMapper mapper,
        ILogger<RecipeService> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<RecipeDto?> GetByIdAsync(int id)
    {
        var recipe = await _unitOfWork.Recipes.GetByIdWithDetailsAsync(id);
        return recipe == null ? null : _mapper.Map<RecipeDto>(recipe);
    }

    public async Task<RecipeDto?> GetByMenuItemIdAsync(int menuItemId)
    {
        var recipe = await _unitOfWork.Recipes.GetByMenuItemIdAsync(menuItemId);
        return recipe == null ? null : _mapper.Map<RecipeDto>(recipe);
    }

    public async Task<PagedResult<RecipeDto>> GetPagedAsync(RecipeFilterDto filter)
    {
        var (items, totalCount) = await _unitOfWork.Recipes.GetPagedAsync(
            filter.Search, filter.SortField, filter.SortOrder, filter.Page, filter.PageSize);

        return new PagedResult<RecipeDto>
        {
            Items = _mapper.Map<List<RecipeDto>>(items),
            TotalCount = totalCount,
            PageNumber = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<RecipeDto> CreateAsync(CreateRecipeDto dto)
    {
        var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(dto.MenuItemId);
        if (menuItem == null)
        {
            throw new InvalidOperationException("Selected menu item was not found");
        }

        var existing = await _unitOfWork.Recipes.GetByMenuItemIdAsync(dto.MenuItemId);
        if (existing != null)
        {
            throw new InvalidOperationException("This menu item already has a recipe");
        }

        await ValidateIngredientsAsync(dto.Ingredients);

        var recipe = new Recipe
        {
            MenuItemId             = dto.MenuItemId,
            PreparationTimeMinutes = dto.PreparationTimeMinutes,
            Instructions            = dto.Instructions,
            IsActive                = dto.IsActive,
            CreatedAt               = DateTime.UtcNow,
            UpdatedAt               = DateTime.UtcNow
        };

        await _unitOfWork.Recipes.AddAsync(recipe);
        await _unitOfWork.SaveChangesAsync(); // flush to get recipe.Id

        ApplyIngredients(recipe.Id, dto.Ingredients);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Recipe created for menu item {MenuItemId}", dto.MenuItemId);

        var created = await _unitOfWork.Recipes.GetByIdWithDetailsAsync(recipe.Id);
        return _mapper.Map<RecipeDto>(created);
    }

    public async Task<RecipeDto> UpdateAsync(int id, CreateRecipeDto dto)
    {
        var recipe = await _unitOfWork.Recipes.GetByIdAsync(id);
        if (recipe == null)
        {
            throw new KeyNotFoundException($"Recipe with ID {id} not found");
        }

        var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(dto.MenuItemId);
        if (menuItem == null)
        {
            throw new InvalidOperationException("Selected menu item was not found");
        }

        if (dto.MenuItemId != recipe.MenuItemId)
        {
            var conflict = await _unitOfWork.Recipes.GetByMenuItemIdAsync(dto.MenuItemId);
            if (conflict != null)
            {
                throw new InvalidOperationException("This menu item already has a recipe");
            }
        }

        await ValidateIngredientsAsync(dto.Ingredients);

        recipe.MenuItemId             = dto.MenuItemId;
        recipe.PreparationTimeMinutes = dto.PreparationTimeMinutes;
        recipe.Instructions            = dto.Instructions;
        recipe.IsActive                = dto.IsActive;
        recipe.UpdatedAt               = DateTime.UtcNow;

        await _unitOfWork.Recipes.UpdateAsync(recipe);

        // Replace-all-ingredients-on-update: mirrors MenuItemService's variant handling.
        await ReplaceIngredientsAsync(id, dto.Ingredients);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Recipe updated: {Id}", id);

        var updated = await _unitOfWork.Recipes.GetByIdWithDetailsAsync(id);
        return _mapper.Map<RecipeDto>(updated);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var recipe = await _unitOfWork.Recipes.GetByIdAsync(id);
        if (recipe == null) return false;

        await _unitOfWork.Recipes.DeleteAsync(recipe);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Recipe deleted: {Id}", id);

        return true;
    }

    public async Task<FoodCostDto> GetFoodCostAsync(int menuItemId)
    {
        var menuItem = await _unitOfWork.MenuItems.GetByIdWithDetailsAsync(menuItemId);
        if (menuItem == null)
        {
            throw new KeyNotFoundException($"Menu item with ID {menuItemId} not found");
        }

        var recipe = await _unitOfWork.Recipes.GetByMenuItemIdAsync(menuItemId);
        var foodCost = recipe?.Ingredients.Sum(i => i.Quantity * i.RawMaterial.CostPerUnit) ?? 0;

        return new FoodCostDto
        {
            MenuItemId    = menuItem.Id,
            MenuItemName  = menuItem.Name,
            MenuItemPrice = menuItem.Price,
            FoodCost      = foodCost
        };
    }

    // ────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────

    private async Task ValidateIngredientsAsync(List<RecipeIngredientInputDto> ingredients)
    {
        if (ingredients == null || ingredients.Count == 0)
        {
            throw new InvalidOperationException("At least one ingredient is required");
        }

        var db = _dbContextAccessor.GetDbContext();
        var distinctIds = ingredients.Select(i => i.RawMaterialId).Distinct().ToList();
        var foundCount = await db.Set<RawMaterial>()
            .Where(r => distinctIds.Contains(r.Id) && r.IsDeleted == false)
            .CountAsync();

        if (foundCount != distinctIds.Count)
        {
            throw new InvalidOperationException("One or more selected raw materials were not found");
        }
    }

    /// <summary>Adds fresh ingredient rows for a newly created recipe (no existing rows to remove).</summary>
    private void ApplyIngredients(int recipeId, List<RecipeIngredientInputDto> ingredients)
    {
        var db = _dbContextAccessor.GetDbContext();
        foreach (var i in ingredients ?? new List<RecipeIngredientInputDto>())
        {
            db.Set<RecipeIngredient>().Add(new RecipeIngredient
            {
                RecipeId      = recipeId,
                RawMaterialId = i.RawMaterialId,
                Quantity      = i.Quantity
            });
        }
    }

    /// <summary>Replaces all ingredient rows for an existing recipe with the submitted list.</summary>
    private async Task ReplaceIngredientsAsync(int recipeId, List<RecipeIngredientInputDto> ingredients)
    {
        var db = _dbContextAccessor.GetDbContext();
        var existing = await db.Set<RecipeIngredient>()
            .Where(i => i.RecipeId == recipeId)
            .ToListAsync();

        db.Set<RecipeIngredient>().RemoveRange(existing);

        ApplyIngredients(recipeId, ingredients);
    }
}
