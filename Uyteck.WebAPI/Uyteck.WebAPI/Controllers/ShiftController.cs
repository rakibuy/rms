// ============================================
// ShiftController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Shift;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/shifts")]
[Authorize]
public class ShiftController : ControllerBase
{
    private readonly IShiftService _shiftService;
    private readonly ILogger<ShiftController> _logger;

    public ShiftController(IShiftService shiftService, ILogger<ShiftController> logger)
    {
        _shiftService = shiftService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> GetById(int id)
    {
        try
        {
            var item = await _shiftService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<ShiftDto> { Success = false, Message = "Shift not found" });
            }

            return Ok(new ApiResponse<ShiftDto> { Success = true, Message = "Shift retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving shift {Id}", id);
            return BadRequest(new ApiResponse<ShiftDto> { Success = false, Message = "Error retrieving shift", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ShiftDto>>>> GetAll()
    {
        try
        {
            var items = await _shiftService.GetAllAsync();
            return Ok(new ApiResponse<List<ShiftDto>> { Success = true, Message = "Shifts retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving shifts");
            return BadRequest(new ApiResponse<List<ShiftDto>> { Success = false, Message = "Error retrieving shifts", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Create([FromBody] CreateShiftDto dto)
    {
        try
        {
            var item = await _shiftService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<ShiftDto> { Success = true, Message = "Shift created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ShiftDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating shift");
            return BadRequest(new ApiResponse<ShiftDto> { Success = false, Message = "Error creating shift", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Update(int id, [FromBody] CreateShiftDto dto)
    {
        try
        {
            var item = await _shiftService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<ShiftDto> { Success = true, Message = "Shift updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ShiftDto> { Success = false, Message = "Shift not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ShiftDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating shift {Id}", id);
            return BadRequest(new ApiResponse<ShiftDto> { Success = false, Message = "Error updating shift", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _shiftService.DeleteAsync(id);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Shift deleted successfully", Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Shift not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting shift {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting shift", Errors = new List<string> { ex.Message } });
        }
    }

    // ── Shift assignments ────────────────────────────────────────────────

    [HttpPost("assignments")]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<ShiftAssignmentDto>>> Assign([FromBody] CreateShiftAssignmentDto dto)
    {
        try
        {
            var item = await _shiftService.AssignAsync(dto);
            return Ok(new ApiResponse<ShiftAssignmentDto> { Success = true, Message = "Employee assigned to shift successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ShiftAssignmentDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning shift");
            return BadRequest(new ApiResponse<ShiftAssignmentDto> { Success = false, Message = "Error assigning shift", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("assignments")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ShiftAssignmentDto>>>> GetAssignments([FromQuery] ShiftAssignmentFilterDto filter)
    {
        try
        {
            var items = await _shiftService.GetAssignmentsAsync(filter);
            return Ok(new ApiResponse<List<ShiftAssignmentDto>> { Success = true, Message = "Shift assignments retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving shift assignments");
            return BadRequest(new ApiResponse<List<ShiftAssignmentDto>> { Success = false, Message = "Error retrieving shift assignments", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("assignments/{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> RemoveAssignment(int id)
    {
        try
        {
            var result = await _shiftService.RemoveAssignmentAsync(id);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Shift assignment removed successfully", Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Shift assignment not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing shift assignment {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error removing shift assignment", Errors = new List<string> { ex.Message } });
        }
    }
}
