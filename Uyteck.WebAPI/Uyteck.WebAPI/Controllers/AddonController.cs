// ============================================
// AddonController.cs
// ============================================
using Uyteck.Application.DTOs.Addon;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AddonController : ControllerBase
{
    private readonly IAddonService _addonService;
    private readonly ILogger<AddonController> _logger;

    public AddonController(IAddonService addonService, ILogger<AddonController> logger)
    {
        _addonService = addonService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<AddonDto>>> GetById(int id)
    {
        try
        {
            var addon = await _addonService.GetByIdAsync(id);
            if (addon == null)
            {
                return NotFound(new ApiResponse<AddonDto>
                {
                    Success = false,
                    Message = "Addon not found"
                });
            }

            return Ok(new ApiResponse<AddonDto>
            {
                Success = true,
                Message = "Addon retrieved successfully",
                Data = addon
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving addon {AddonId}", id);
            return BadRequest(new ApiResponse<AddonDto>
            {
                Success = false,
                Message = "Error retrieving addon",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<AddonDto>>>> GetAll()
    {
        try
        {
            var addons = await _addonService.GetAllWithoutPaginationAsync();
            return Ok(new ApiResponse<List<AddonDto>>
            {
                Success = true,
                Message = "Addons retrieved successfully",
                Data = addons
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving addons");
            return BadRequest(new ApiResponse<List<AddonDto>>
            {
                Success = false,
                Message = "Error retrieving addons",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<AddonDto>>>> GetPaged([FromBody] AddonFilterDto filter)
    {
        try
        {
            var result = await _addonService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<AddonDto>>
            {
                Success = true,
                Message = "Addons retrieved successfully",
                Data = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged addons");
            return BadRequest(new ApiResponse<PagedResult<AddonDto>>
            {
                Success = false,
                Message = "Error retrieving addons",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<AddonDto>>> Create([FromBody] CreateAddonDto dto)
    {
        try
        {
            var addon = await _addonService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = addon.Id },
                new ApiResponse<AddonDto>
                {
                    Success = true,
                    Message = "Addon created successfully",
                    Data = addon
                });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AddonDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating addon");
            return BadRequest(new ApiResponse<AddonDto>
            {
                Success = false,
                Message = "Error creating addon",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<AddonDto>>> Update(int id, [FromBody] CreateAddonDto dto)
    {
        try
        {
            var addon = await _addonService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<AddonDto>
            {
                Success = true,
                Message = "Addon updated successfully",
                Data = addon
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<AddonDto>
            {
                Success = false,
                Message = "Addon not found"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AddonDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating addon {AddonId}", id);
            return BadRequest(new ApiResponse<AddonDto>
            {
                Success = false,
                Message = "Error updating addon",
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
            var result = await _addonService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool>
                {
                    Success = false,
                    Message = "Addon not found"
                });
            }

            return Ok(new ApiResponse<bool>
            {
                Success = true,
                Message = "Addon deleted successfully",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting addon {AddonId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting addon",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
