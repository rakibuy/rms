// ============================================
// RoleController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Role;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoleController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly ILogger<RoleController> _logger;

    public RoleController(IRoleService roleService, ILogger<RoleController> logger)
    {
        _roleService = roleService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<RoleDto>>> GetById(int id)
    {
        try
        {
            var role = await _roleService.GetByIdAsync(id);
            if (role == null)
            {
                return NotFound(new ApiResponse<RoleDto>
                {
                    Success = false,
                    Message = "Role not found"
                });
            }

            return Ok(new ApiResponse<RoleDto>
            {
                Success = true,
                Message = "Role retrieved successfully",
                Data = role
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving role {RoleId}", id);
            return BadRequest(new ApiResponse<RoleDto>
            {
                Success = false,
                Message = "Error retrieving role",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<RoleDto>>>> GetAll()
    {
        try
        {
            var roles = await _roleService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<RoleDto>>
            {
                Success = true,
                Message = "Roles retrieved successfully",
                Data = roles
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving roles");
            return BadRequest(new ApiResponse<List<RoleDto>>
            {
                Success = false,
                Message = "Error retrieving roles",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Create([FromBody] CreateRoleDto dto)
    {
        try
        {
            var role = await _roleService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = role.Id },
                new ApiResponse<RoleDto>
                {
                    Success = true,
                    Message = "Role created successfully",
                    Data = role
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating role");
            return BadRequest(new ApiResponse<RoleDto>
            {
                Success = false,
                Message = "Error creating role",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Update(int id, [FromBody] CreateRoleDto dto)
    {
        try
        {
            var role = await _roleService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<RoleDto>
            {
                Success = true,
                Message = "Role updated successfully",
                Data = role
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<RoleDto>
            {
                Success = false,
                Message = "Role not found"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating role {RoleId}", id);
            return BadRequest(new ApiResponse<RoleDto>
            {
                Success = false,
                Message = "Error updating role",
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
            var result = await _roleService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Role not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Role deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting role {RoleId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting role",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("assign-permissions")]
    [RequirePermission(PermissionType.ASSIGN)]
    public async Task<ActionResult<ApiResponse<bool>>> AssignPermissions([FromBody] AssignPermissionsDto dto)
    {
        try
        {
            var userId = int.Parse(User.FindFirst("userId")?.Value ?? "0");
            var result = await _roleService.AssignPermissionsAsync(dto, userId);

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Permissions assigned successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning permissions to role");
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error assigning permissions",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/hierarchy")]
    public async Task<ActionResult<ApiResponse<List<RoleDto>>>> GetHierarchy(int id)
    {
        try
        {
            var hierarchy = await _roleService.GetRoleHierarchyAsync(id);
            return Ok(new ApiResponse<List<RoleDto>>
            {
                Success = true,
                Message = "Role hierarchy retrieved successfully",
                Data = hierarchy
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving role hierarchy");
            return BadRequest(new ApiResponse<List<RoleDto>>
            {
                Success = false,
                Message = "Error retrieving role hierarchy",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
