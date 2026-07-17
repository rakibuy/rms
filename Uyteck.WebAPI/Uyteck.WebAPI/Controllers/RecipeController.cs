// ============================================
// RecipeController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Recipe;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/recipes")]
[Authorize]
public class RecipeController : ControllerBase
{
    private readonly IRecipeService _recipeService;
    private readonly ILogger<RecipeController> _logger;

    public RecipeController(IRecipeService recipeService, ILogger<RecipeController> logger)
    {
        _recipeService = recipeService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> GetById(int id)
    {
        try
        {
            var recipe = await _recipeService.GetByIdAsync(id);
            if (recipe == null)
            {
                return NotFound(new ApiResponse<RecipeDto> { Success = false, Message = "Recipe not found" });
            }

            return Ok(new ApiResponse<RecipeDto> { Success = true, Message = "Recipe retrieved successfully", Data = recipe });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving recipe {Id}", id);
            return BadRequest(new ApiResponse<RecipeDto>
            {
                Success = false,
                Message = "Error retrieving recipe",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("by-menu-item/{menuItemId}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> GetByMenuItem(int menuItemId)
    {
        try
        {
            var recipe = await _recipeService.GetByMenuItemIdAsync(menuItemId);
            if (recipe == null)
            {
                return NotFound(new ApiResponse<RecipeDto> { Success = false, Message = "This menu item has no recipe" });
            }

            return Ok(new ApiResponse<RecipeDto> { Success = true, Message = "Recipe retrieved successfully", Data = recipe });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving recipe for menu item {MenuItemId}", menuItemId);
            return BadRequest(new ApiResponse<RecipeDto>
            {
                Success = false,
                Message = "Error retrieving recipe",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<RecipeDto>>>> GetPaged([FromBody] RecipeFilterDto filter)
    {
        try
        {
            var result = await _recipeService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<RecipeDto>> { Success = true, Message = "Recipes retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged recipes");
            return BadRequest(new ApiResponse<PagedResult<RecipeDto>>
            {
                Success = false,
                Message = "Error retrieving recipes",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("food-cost/{menuItemId}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<FoodCostDto>>> GetFoodCost(int menuItemId)
    {
        try
        {
            var result = await _recipeService.GetFoodCostAsync(menuItemId);
            return Ok(new ApiResponse<FoodCostDto> { Success = true, Message = "Food cost calculated successfully", Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<FoodCostDto> { Success = false, Message = "Menu item not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating food cost for menu item {MenuItemId}", menuItemId);
            return BadRequest(new ApiResponse<FoodCostDto>
            {
                Success = false,
                Message = "Error calculating food cost",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> Create([FromBody] CreateRecipeDto dto)
    {
        try
        {
            var recipe = await _recipeService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = recipe.Id },
                new ApiResponse<RecipeDto> { Success = true, Message = "Recipe created successfully", Data = recipe });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RecipeDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating recipe");
            return BadRequest(new ApiResponse<RecipeDto>
            {
                Success = false,
                Message = "Error creating recipe",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RecipeDto>>> Update(int id, [FromBody] CreateRecipeDto dto)
    {
        try
        {
            var recipe = await _recipeService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<RecipeDto> { Success = true, Message = "Recipe updated successfully", Data = recipe });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<RecipeDto> { Success = false, Message = "Recipe not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RecipeDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating recipe {Id}", id);
            return BadRequest(new ApiResponse<RecipeDto>
            {
                Success = false,
                Message = "Error updating recipe",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _recipeService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Recipe not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Recipe deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting recipe {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting recipe",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
