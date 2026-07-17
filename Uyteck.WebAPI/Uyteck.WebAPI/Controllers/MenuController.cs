using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Menu;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MenuController : ControllerBase
{
    private readonly IMenuService _menuService;
    private readonly ILogger<MenuController> _logger;

    public MenuController(IMenuService menuService, ILogger<MenuController> logger)
    {
        _menuService = menuService;
        _logger = logger;
    }

    /// <summary>
    /// Get menu by ID - Requires READ permission
    /// </summary>
    [HttpGet("{id}")]
    
    public async Task<ActionResult<ApiResponse<MenuDto>>> GetById(int id)
    {
        try
        {
            var menu = await _menuService.GetByIdAsync(id);
            if (menu == null)
            {
                return NotFound(new ApiResponse<MenuDto>
                {
                    Success = false,
                    Message = "Menu not found"
                });
            }

            return Ok(new ApiResponse<MenuDto>
            {
                Success = true,
                Message = "Menu retrieved successfully",
                Data = menu
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu {MenuId}", id);
            return BadRequest(new ApiResponse<MenuDto>
            {
                Success = false,
                Message = "Error retrieving menu",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get all menus - Requires READ permission
    /// </summary>
    [HttpGet]
    
    public async Task<ActionResult<ApiResponse<List<MenuDto>>>> GetAll()
    {
        try
        {
            var menus = await _menuService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<MenuDto>>
            {
                Success = true,
                Message = "Menus retrieved successfully",
                Data = menus
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menus");
            return BadRequest(new ApiResponse<List<MenuDto>>
            {
                Success = false,
                Message = "Error retrieving menus",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get menu hierarchy (tree structure) - Requires READ permission
    /// Uses SP: sp_get_menu_hierarchy
    /// </summary>
    [HttpGet("hierarchy")]
    
    public async Task<ActionResult<ApiResponse<List<MenuDto>>>> GetHierarchy()
    {
        try
        {
            var menus = await _menuService.GetMenuHierarchyAsync();
            return Ok(new ApiResponse<List<MenuDto>>
            {
                Success = true,
                Message = "Menu hierarchy retrieved successfully",
                Data = menus
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu hierarchy");
            return BadRequest(new ApiResponse<List<MenuDto>>
            {
                Success = false,
                Message = "Error retrieving menu hierarchy",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get authorized menus for current user
    /// Uses SP: sp_get_user_authorized_menus
    /// </summary>
    [HttpGet("user-menus")]
    public async Task<ActionResult<ApiResponse<List<MenuDto>>>> GetUserMenus()
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            var menus = await _menuService.GetUserAuthorizedMenusAsync(userId);

            return Ok(new ApiResponse<List<MenuDto>>
            {
                Success = true,
                Message = "User menus retrieved successfully",
                Data = menus
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user menus");
            return BadRequest(new ApiResponse<List<MenuDto>>
            {
                Success = false,
                Message = "Error retrieving user menus",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Create new menu - Requires CREATE permission
    /// Supports: PARENT (no URL), CHILD (with URL), EXTERNAL (external link)
    /// </summary>
    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<MenuDto>>> Create([FromBody] CreateMenuDto dto)
    {
        try
        {
            // Validation: PARENT type should not have URL
            if (dto.MenuType?.Equals("PARENT", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrEmpty(dto.Url))
            {
                return BadRequest(new ApiResponse<MenuDto>
                {
                    Success = false,
                    Message = "PARENT type menu cannot have URL",
                    Errors = new List<string> { "Remove URL for PARENT menu type" }
                });
            }

            // Validation: CHILD/EXTERNAL must have URL
            if ((dto.MenuType?.Equals("CHILD", StringComparison.OrdinalIgnoreCase) == true || 
                 dto.MenuType?.Equals("EXTERNAL", StringComparison.OrdinalIgnoreCase) == true)
                && string.IsNullOrEmpty(dto.Url))
            {
                return BadRequest(new ApiResponse<MenuDto>
                {
                    Success = false,
                    Message = $"{dto.MenuType} type menu must have URL",
                    Errors = new List<string> { "URL is required" }
                });
            }

            var menu = await _menuService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = menu.Id },
                new ApiResponse<MenuDto>
                {
                    Success = true,
                    Message = "Menu created successfully",
                    Data = menu
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu");
            return BadRequest(new ApiResponse<MenuDto>
            {
                Success = false,
                Message = "Error creating menu",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Update menu - Requires UPDATE permission
    /// </summary>
    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<MenuDto>>> Update(int id, [FromBody] UpdateMenuDto dto)
    {
        try
        {
            // Same validations as Create
            if (dto.MenuType?.Equals("PARENT", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrEmpty(dto.Url))
            {
                return BadRequest(new ApiResponse<MenuDto>
                {
                    Success = false,
                    Message = "PARENT type menu cannot have URL"
                });
            }

            if ((dto.MenuType?.Equals("CHILD", StringComparison.OrdinalIgnoreCase) == true || 
                 dto.MenuType?.Equals("EXTERNAL", StringComparison.OrdinalIgnoreCase) == true)
                && string.IsNullOrEmpty(dto.Url))
            {
                return BadRequest(new ApiResponse<MenuDto>
                {
                    Success = false,
                    Message = $"{dto.MenuType} type menu must have URL"
                });
            }

            var menu = await _menuService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<MenuDto>
            {
                Success = true,
                Message = "Menu updated successfully",
                Data = menu
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<MenuDto>
            {
                Success = false,
                Message = "Menu not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating menu {MenuId}", id);
            return BadRequest(new ApiResponse<MenuDto>
            {
                Success = false,
                Message = "Error updating menu",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Delete menu - Requires DELETE permission
    /// </summary>
    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _menuService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Menu not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Menu deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting menu {MenuId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting menu",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}