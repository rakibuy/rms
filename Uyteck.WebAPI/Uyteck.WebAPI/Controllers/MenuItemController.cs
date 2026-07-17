// ============================================
// MenuItemController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MenuItem;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/menu-items")]
[Authorize]
public class MenuItemController : ControllerBase
{
    private readonly IMenuItemService _menuItemService;
    private readonly ILogger<MenuItemController> _logger;

    public MenuItemController(IMenuItemService menuItemService, ILogger<MenuItemController> logger)
    {
        _menuItemService = menuItemService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> GetById(int id)
    {
        try
        {
            var item = await _menuItemService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<MenuItemDto>
                {
                    Success = false,
                    Message = "Menu item not found"
                });
            }

            return Ok(new ApiResponse<MenuItemDto>
            {
                Success = true,
                Message = "Menu item retrieved successfully",
                Data = item
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu item {MenuItemId}", id);
            return BadRequest(new ApiResponse<MenuItemDto>
            {
                Success = false,
                Message = "Error retrieving menu item",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<MenuItemDto>>>> GetAll()
    {
        try
        {
            var items = await _menuItemService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<MenuItemDto>>
            {
                Success = true,
                Message = "Menu items retrieved successfully",
                Data = items
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving menu items");
            return BadRequest(new ApiResponse<List<MenuItemDto>>
            {
                Success = false,
                Message = "Error retrieving menu items",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<MenuItemDto>>>> GetPaged([FromBody] MenuItemFilterDto filter)
    {
        try
        {
            var result = await _menuItemService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<MenuItemDto>>
            {
                Success = true,
                Message = "Menu items retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged menu items");
            return BadRequest(new ApiResponse<PagedResult<MenuItemDto>>
            {
                Success = false,
                Message = "Error retrieving menu items",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> Create([FromBody] CreateMenuItemDto dto)
    {
        try
        {
            var item = await _menuItemService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<MenuItemDto>
                {
                    Success = true,
                    Message = "Menu item created successfully",
                    Data = item
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MenuItemDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating menu item");
            return BadRequest(new ApiResponse<MenuItemDto>
            {
                Success = false,
                Message = "Error creating menu item",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<MenuItemDto>>> Update(int id, [FromBody] CreateMenuItemDto dto)
    {
        try
        {
            var item = await _menuItemService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<MenuItemDto>
            {
                Success = true,
                Message = "Menu item updated successfully",
                Data = item
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<MenuItemDto>
            {
                Success = false,
                Message = "Menu item not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MenuItemDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating menu item {MenuItemId}", id);
            return BadRequest(new ApiResponse<MenuItemDto>
            {
                Success = false,
                Message = "Error updating menu item",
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
            var result = await _menuItemService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Menu item not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Menu item deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting menu item {MenuItemId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting menu item",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
