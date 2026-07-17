// ============================================
// AttendanceController.cs
// ============================================
using Uyteck.Application.DTOs.Attendance;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _attendanceService;
    private readonly ILogger<AttendanceController> _logger;

    public AttendanceController(IAttendanceService attendanceService, ILogger<AttendanceController> logger)
    {
        _attendanceService = attendanceService;
        _logger = logger;
    }

    [HttpPost("check-in/{employeeProfileId}")]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<AttendanceDto>>> CheckIn(int employeeProfileId)
    {
        try
        {
            var item = await _attendanceService.CheckInAsync(employeeProfileId);
            return Ok(new ApiResponse<AttendanceDto> { Success = true, Message = "Checked in successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking in employee {EmployeeProfileId}", employeeProfileId);
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = "Error checking in", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("check-out/{employeeProfileId}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<AttendanceDto>>> CheckOut(int employeeProfileId)
    {
        try
        {
            var item = await _attendanceService.CheckOutAsync(employeeProfileId);
            return Ok(new ApiResponse<AttendanceDto> { Success = true, Message = "Checked out successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking out employee {EmployeeProfileId}", employeeProfileId);
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = "Error checking out", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet("employee/{employeeProfileId}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<AttendanceDto>>>> GetByEmployee(int employeeProfileId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var items = await _attendanceService.GetByEmployeeAsync(employeeProfileId, startDate, endDate);
            return Ok(new ApiResponse<List<AttendanceDto>> { Success = true, Message = "Attendance retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving attendance for employee {EmployeeProfileId}", employeeProfileId);
            return BadRequest(new ApiResponse<List<AttendanceDto>> { Success = false, Message = "Error retrieving attendance", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<AttendanceDto>>>> GetPaged([FromBody] AttendanceFilterDto filter)
    {
        try
        {
            var result = await _attendanceService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<AttendanceDto>> { Success = true, Message = "Attendance retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged attendance");
            return BadRequest(new ApiResponse<PagedResult<AttendanceDto>> { Success = false, Message = "Error retrieving attendance", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("manual")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<AttendanceDto>>> MarkManual([FromBody] ManualAttendanceDto dto)
    {
        try
        {
            var item = await _attendanceService.MarkManualAsync(dto);
            return Ok(new ApiResponse<AttendanceDto> { Success = true, Message = "Attendance updated successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking manual attendance");
            return BadRequest(new ApiResponse<AttendanceDto> { Success = false, Message = "Error updating attendance", Errors = new List<string> { ex.Message } });
        }
    }
}
