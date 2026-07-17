// ============================================
// IpRestrictionRuleController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.IpRestriction;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

/// <summary>Admin-only CRUD for IP allow/block rules enforced by IpRestrictionMiddleware.</summary>
[ApiController]
[Route("api/ip-restriction-rules")]
[Authorize]
public class IpRestrictionRuleController : ControllerBase
{
    private readonly IIpRestrictionRuleService _service;
    private readonly ILogger<IpRestrictionRuleController> _logger;

    public IpRestrictionRuleController(IIpRestrictionRuleService service, ILogger<IpRestrictionRuleController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<IpRestrictionRuleDto>>> GetById(int id)
    {
        try
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = "IP restriction rule not found" });
            }
            return Ok(new ApiResponse<IpRestrictionRuleDto> { Success = true, Message = "IP restriction rule retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving IP restriction rule {Id}", id);
            return BadRequest(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = "Error retrieving IP restriction rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<IpRestrictionRuleDto>>>> GetPaged([FromBody] IpRestrictionRuleFilterDto filter)
    {
        try
        {
            var result = await _service.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<IpRestrictionRuleDto>> { Success = true, Message = "IP restriction rules retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged IP restriction rules");
            return BadRequest(new ApiResponse<PagedResult<IpRestrictionRuleDto>> { Success = false, Message = "Error retrieving IP restriction rules", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<IpRestrictionRuleDto>>> Create([FromBody] CreateIpRestrictionRuleDto dto)
    {
        try
        {
            var item = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<IpRestrictionRuleDto> { Success = true, Message = "IP restriction rule created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating IP restriction rule");
            return BadRequest(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = "Error creating IP restriction rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<IpRestrictionRuleDto>>> Update(int id, [FromBody] CreateIpRestrictionRuleDto dto)
    {
        try
        {
            var item = await _service.UpdateAsync(id, dto);
            return Ok(new ApiResponse<IpRestrictionRuleDto> { Success = true, Message = "IP restriction rule updated successfully", Data = item });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating IP restriction rule {Id}", id);
            return BadRequest(new ApiResponse<IpRestrictionRuleDto> { Success = false, Message = "Error updating IP restriction rule", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "IP restriction rule not found" });
            }
            return Ok(new ApiResponse<bool> { Success = true, Message = "IP restriction rule deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting IP restriction rule {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting IP restriction rule", Errors = new List<string> { ex.Message } });
        }
    }
}
