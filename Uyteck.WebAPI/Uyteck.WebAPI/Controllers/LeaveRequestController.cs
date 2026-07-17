// ============================================
// LeaveRequestController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.LeaveRequest;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/leave-requests")]
[Authorize]
public class LeaveRequestController : ControllerBase
{
    private readonly ILeaveRequestService _leaveRequestService;
    private readonly ILogger<LeaveRequestController> _logger;

    public LeaveRequestController(ILeaveRequestService leaveRequestService, ILogger<LeaveRequestController> logger)
    {
        _leaveRequestService = leaveRequestService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> GetById(int id)
    {
        try
        {
            var item = await _leaveRequestService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Leave request not found" });
            }

            return Ok(new ApiResponse<LeaveRequestDto> { Success = true, Message = "Leave request retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving leave request {Id}", id);
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Error retrieving leave request", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<LeaveRequestDto>>>> GetPaged([FromBody] LeaveRequestFilterDto filter)
    {
        try
        {
            var result = await _leaveRequestService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<LeaveRequestDto>> { Success = true, Message = "Leave requests retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged leave requests");
            return BadRequest(new ApiResponse<PagedResult<LeaveRequestDto>> { Success = false, Message = "Error retrieving leave requests", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Create([FromBody] CreateLeaveRequestDto dto)
    {
        try
        {
            var item = await _leaveRequestService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<LeaveRequestDto> { Success = true, Message = "Leave request created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating leave request");
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Error creating leave request", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/approve")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Approve(int id)
    {
        try
        {
            var item = await _leaveRequestService.ApproveAsync(id, CurrentUserId);
            return Ok(new ApiResponse<LeaveRequestDto> { Success = true, Message = "Leave request approved successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Leave request not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving leave request {Id}", id);
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Error approving leave request", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/reject")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Reject(int id)
    {
        try
        {
            var item = await _leaveRequestService.RejectAsync(id, CurrentUserId);
            return Ok(new ApiResponse<LeaveRequestDto> { Success = true, Message = "Leave request rejected", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Leave request not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting leave request {Id}", id);
            return BadRequest(new ApiResponse<LeaveRequestDto> { Success = false, Message = "Error rejecting leave request", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Cancel(int id)
    {
        try
        {
            var result = await _leaveRequestService.CancelAsync(id);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Leave request cancelled successfully", Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Leave request not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling leave request {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error cancelling leave request", Errors = new List<string> { ex.Message } });
        }
    }
}
