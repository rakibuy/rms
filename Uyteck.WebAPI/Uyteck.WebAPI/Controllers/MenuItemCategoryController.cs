// ============================================
// MenuItemCategoryController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItemCategory;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/menu-item-categories")]
[Authorize]
public class MenuItemCategoryController : ControllerBase
{
    private readonly IMenuItemCategoryService _categoryService;
    private readonly ILogger<MenuItemCategoryController> _logger;

    public MenuItemCategoryController(IMenuItemCategoryService categoryService, ILogger<MenuItemCategoryController> logger)
    {
        _categoryService = categoryService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<MenuItemCategoryDto>>> GetById(int id)
    {
        try
        {
            var category = await _categoryService.GetByIdAsync(id);
            if (category == null)
            {
                return NotFound(new ApiResponse<MenuItemCategoryDto>
                {
                    Success = false,
                    Message = "Menu item category not found"
                });
            }

            return Ok(new ApiResponse<MenuItemCategoryDto>
            {
                Success = true,
                Message = "Menu item category retrieved successfully",
                Data = category
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu item category {CategoryId}", id);
            return BadRequest(new ApiResponse<MenuItemCategoryDto>
            {
                Success = false,
                Message = "Error retrieving menu item category",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<MenuItemCategoryDto>>>> GetAll()
    {
        try
        {
            var categories = await _categoryService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<MenuItemCategoryDto>>
            {
                Success = true,
                Message = "Menu item categories retrieved successfully",
                Data = categories
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu item categories");
            return BadRequest(new ApiResponse<List<MenuItemCategoryDto>>
            {
                Success = false,
                Message = "Error retrieving menu item categories",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<MenuItemCategoryDto>>>> GetPaged([FromBody] MenuItemCategoryFilterDto filter)
    {
        try
        {
            var result = await _categoryService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<MenuItemCategoryDto>>
            {
                Success = true,
                Message = "Menu item categories retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged menu item categories");
            return BadRequest(new ApiResponse<PagedResult<MenuItemCategoryDto>>
            {
                Success = false,
                Message = "Error retrieving menu item categories",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<MenuItemCategoryDto>>> Create([FromBody] CreateMenuItemCategoryDto dto)
    {
        try
        {
            var category = await _categoryService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = category.Id },
                new ApiResponse<MenuItemCategoryDto>
                {
                    Success = true,
                    Message = "Menu item category created successfully",
                    Data = category
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MenuItemCategoryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu item category");
            return BadRequest(new ApiResponse<MenuItemCategoryDto>
            {
                Success = false,
                Message = "Error creating menu item category",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<MenuItemCategoryDto>>> Update(int id, [FromBody] CreateMenuItemCategoryDto dto)
    {
        try
        {
            var category = await _categoryService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<MenuItemCategoryDto>
            {
                Success = true,
                Message = "Menu item category updated successfully",
                Data = category
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<MenuItemCategoryDto>
            {
                Success = false,
                Message = "Menu item category not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MenuItemCategoryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating menu item category {CategoryId}", id);
            return BadRequest(new ApiResponse<MenuItemCategoryDto>
            {
                Success = false,
                Message = "Error updating menu item category",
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
            var result = await _categoryService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Menu item category not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Menu item category deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting menu item category {CategoryId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting menu item category",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
