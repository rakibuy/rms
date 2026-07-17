// ============================================
// MembershipLevelController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.MembershipLevel;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/membership-levels")]
[Authorize]
public class MembershipLevelController : ControllerBase
{
    private readonly IMembershipLevelService _service;
    private readonly ILogger<MembershipLevelController> _logger;

    public MembershipLevelController(IMembershipLevelService service, ILogger<MembershipLevelController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<MembershipLevelDto>>> GetById(int id)
    {
        try
        {
            var level = await _service.GetByIdAsync(id);
            if (level == null)
            {
                return NotFound(new ApiResponse<MembershipLevelDto> { Success = false, Message = "Membership level not found" });
            }

            return Ok(new ApiResponse<MembershipLevelDto> { Success = true, Message = "Membership level retrieved successfully", Data = level });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving membership level {Id}", id);
            return BadRequest(new ApiResponse<MembershipLevelDto>
            {
                Success = false,
                Message = "Error retrieving membership level",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<MembershipLevelDto>>>> GetAll()
    {
        try
        {
            var levels = await _service.GetAllAsync();
            return Ok(new ApiResponse<List<MembershipLevelDto>> { Success = true, Message = "Membership levels retrieved successfully", Data = levels });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving membership levels");
            return BadRequest(new ApiResponse<List<MembershipLevelDto>>
            {
                Success = false,
                Message = "Error retrieving membership levels",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<MembershipLevelDto>>> Create([FromBody] CreateMembershipLevelDto dto)
    {
        try
        {
            var level = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = level.Id },
                new ApiResponse<MembershipLevelDto> { Success = true, Message = "Membership level created successfully", Data = level });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MembershipLevelDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating membership level");
            return BadRequest(new ApiResponse<MembershipLevelDto>
            {
                Success = false,
                Message = "Error creating membership level",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<MembershipLevelDto>>> Update(int id, [FromBody] CreateMembershipLevelDto dto)
    {
        try
        {
            var level = await _service.UpdateAsync(id, dto);
            return Ok(new ApiResponse<MembershipLevelDto> { Success = true, Message = "Membership level updated successfully", Data = level });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<MembershipLevelDto> { Success = false, Message = "Membership level not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<MembershipLevelDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating membership level {Id}", id);
            return BadRequest(new ApiResponse<MembershipLevelDto>
            {
                Success = false,
                Message = "Error updating membership level",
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
            var result = await _service.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Membership level not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Membership level deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting membership level {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting membership level",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
