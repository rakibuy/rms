using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.RoleMenuPermission;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/rolemenu")]
[Authorize]
public class RoleMenuPermissionController : ControllerBase
{
    private readonly IRoleMenuPermissionService _roleMenuPermissionService;
    private readonly ILogger<RoleMenuPermissionController> _logger;

    public RoleMenuPermissionController(
        IRoleMenuPermissionService roleMenuPermissionService,
        ILogger<RoleMenuPermissionController> logger)
    {
        _roleMenuPermissionService = roleMenuPermissionService;
        _logger = logger;
    }

    /// <summary>
    /// Get role-menu permission by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<RoleMenuPermissionDto>>> GetById(int id)
    {
        try
        {
            var permission = await _roleMenuPermissionService.GetByIdAsync(id);
            if (permission == null)
            {
                return NotFound(new ApiResponse<RoleMenuPermissionDto>
                {
                    Success = false,
                    Message = "Permission not found"
                });
            }

            return Ok(new ApiResponse<RoleMenuPermissionDto>
            {
                Success = true,
                Message = "Permission retrieved successfully",
                Data = permission
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permission {PermissionId}", id);
            return BadRequest(new ApiResponse<RoleMenuPermissionDto>
            {
                Success = false,
                Message = "Error retrieving permission",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get all role-menu permissions
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<RoleMenuPermissionDto>>>> GetAll()
    {
        try
        {
            var permissions = await _roleMenuPermissionService.GetAllAsync();
            return Ok(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = true,
                Message = "Permissions retrieved successfully",
                Data = permissions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions");
            return BadRequest(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = false,
                Message = "Error retrieving permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get permissions by role ID
    /// </summary>
    [HttpGet("role/{roleId}")]
    public async Task<ActionResult<ApiResponse<List<RoleMenuPermissionDto>>>> GetByRoleId(int roleId)
    {
        try
        {
            var permissions = await _roleMenuPermissionService.GetByRoleIdDetailedAsync(roleId);
            return Ok(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = true,
                Message = "Role permissions retrieved successfully",
                Data = permissions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions for role {RoleId}", roleId);
            return BadRequest(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = false,
                Message = "Error retrieving role permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get permissions by menu ID
    /// </summary>
    [HttpGet("menu/{menuId}")]
    public async Task<ActionResult<ApiResponse<List<RoleMenuPermissionDto>>>> GetByMenuId(int menuId)
    {
        try
        {
            var permissions = await _roleMenuPermissionService.GetByMenuIdDetailedAsync(menuId);
            return Ok(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = true,
                Message = "Menu permissions retrieved successfully",
                Data = permissions
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions for menu {MenuId}", menuId);
            return BadRequest(new ApiResponse<List<RoleMenuPermissionDto>>
            {
                Success = false,
                Message = "Error retrieving menu permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Get role permissions grid for UI
    /// </summary>
    [HttpGet("role/{roleId}/grid")]
    public async Task<ActionResult<ApiResponse<RolePermissionsGridDto>>> GetRolePermissionsGrid(int roleId)
    {
        try
        {
            var grid = await _roleMenuPermissionService.GetRolePermissionsGridAsync(roleId);
            return Ok(new ApiResponse<RolePermissionsGridDto>
            {
                Success = true,
                Message = "Role permissions grid retrieved successfully",
                Data = grid
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving permissions grid for role {RoleId}", roleId);
            return BadRequest(new ApiResponse<RolePermissionsGridDto>
            {
                Success = false,
                Message = "Error retrieving permissions grid",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Create a new role-menu permission
    /// </summary>
    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<RoleMenuPermissionDto>>> Create([FromBody] CreateRoleMenuPermissionDto dto)
    {
        try
        {
            var permission = await _roleMenuPermissionService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = permission.Id },
                new ApiResponse<RoleMenuPermissionDto>
                {
                    Success = true,
                    Message = "Permission created successfully",
                    Data = permission
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating permission");
            return BadRequest(new ApiResponse<RoleMenuPermissionDto>
            {
                Success = false,
                Message = "Error creating permission",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Update an existing role-menu permission
    /// </summary>
    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RoleMenuPermissionDto>>> Update(int id, [FromBody] UpdateRoleMenuPermissionDto dto)
    {
        try
        {
            var permission = await _roleMenuPermissionService.UpdateAsync(id, dto);
            if (permission == null)
            {
                return NotFound(new ApiResponse<RoleMenuPermissionDto>
                {
                    Success = false,
                    Message = "Permission not found"
                });
            }

            return Ok(new ApiResponse<RoleMenuPermissionDto>
            {
                Success = true,
                Message = "Permission updated successfully",
                Data = permission
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating permission {PermissionId}", id);
            return BadRequest(new ApiResponse<RoleMenuPermissionDto>
            {
                Success = false,
                Message = "Error updating permission",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Delete a role-menu permission
    /// </summary>
    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _roleMenuPermissionService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Permission not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Permission deleted successfully",
                Data = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting permission {PermissionId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting permission",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Save role permissions (bulk update for UI grid)
    /// </summary>
    [HttpPost("save")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<bool>>> SaveRolePermissions([FromBody] SaveRolePermissionsDto dto)
    {
        try
        {
            var result = await _roleMenuPermissionService.SaveRolePermissionsAsync(dto);
            return Ok(new ApiResponse<bool>
            {
                Success = result,
                Message = result ? "Permissions saved successfully" : "Failed to save permissions",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving permissions for role {RoleId}", dto.RoleId);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error saving permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>
    /// Check if a role has specific permission for a menu
    /// </summary>
    [HttpGet("check")]
    public async Task<ActionResult<ApiResponse<bool>>> CheckPermission(
        [FromQuery] int roleId, 
        [FromQuery] int menuId, 
        [FromQuery] string permissionType)
    {
        try
        {
            // Validate permission type format
            var validPermissionTypes = new[] { "CREATE", "READ", "UPDATE", "DELETE", "EXPORT", "IMPORT", "APPROVE", "ASSIGN" };
            var normalizedPermType = permissionType?.ToUpper() ?? string.Empty;

            if (!validPermissionTypes.Contains(normalizedPermType))
            {
                return BadRequest(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Invalid permission type"
                });
            }

            var hasPermission = await _roleMenuPermissionService.HasPermissionAsync(roleId, menuId, normalizedPermType);
            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Permission checked successfully",
                Data = hasPermission
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking permission");
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error checking permission",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
