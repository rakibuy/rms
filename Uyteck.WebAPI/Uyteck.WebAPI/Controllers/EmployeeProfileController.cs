// ============================================
// EmployeeProfileController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.EmployeeProfile;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/employee-profiles")]
[Authorize]
public class EmployeeProfileController : ControllerBase
{
    private readonly IEmployeeProfileService _employeeProfileService;
    private readonly ILogger<EmployeeProfileController> _logger;

    public EmployeeProfileController(IEmployeeProfileService employeeProfileService, ILogger<EmployeeProfileController> logger)
    {
        _employeeProfileService = employeeProfileService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<EmployeeProfileDto>>> GetById(int id)
    {
        try
        {
            var item = await _employeeProfileService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<EmployeeProfileDto> { Success = false, Message = "Employee profile not found" });
            }

            return Ok(new ApiResponse<EmployeeProfileDto> { Success = true, Message = "Employee profile retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving employee profile {Id}", id);
            return BadRequest(new ApiResponse<EmployeeProfileDto>
            {
                Success = false,
                Message = "Error retrieving employee profile",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmployeeProfileDto>>>> GetPaged([FromBody] EmployeeProfileFilterDto filter)
    {
        try
        {
            var result = await _employeeProfileService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<EmployeeProfileDto>> { Success = true, Message = "Employee profiles retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged employee profiles");
            return BadRequest(new ApiResponse<PagedResult<EmployeeProfileDto>>
            {
                Success = false,
                Message = "Error retrieving employee profiles",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<EmployeeProfileDto>>> Create([FromBody] CreateEmployeeProfileDto dto)
    {
        try
        {
            var item = await _employeeProfileService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<EmployeeProfileDto> { Success = true, Message = "Employee profile created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<EmployeeProfileDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating employee profile");
            return BadRequest(new ApiResponse<EmployeeProfileDto>
            {
                Success = false,
                Message = "Error creating employee profile",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<EmployeeProfileDto>>> Update(int id, [FromBody] UpdateEmployeeProfileDto dto)
    {
        try
        {
            var item = await _employeeProfileService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<EmployeeProfileDto> { Success = true, Message = "Employee profile updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<EmployeeProfileDto> { Success = false, Message = "Employee profile not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<EmployeeProfileDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating employee profile {Id}", id);
            return BadRequest(new ApiResponse<EmployeeProfileDto>
            {
                Success = false,
                Message = "Error updating employee profile",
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
            var result = await _employeeProfileService.DeleteAsync(id);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Employee profile deleted successfully", Data = result });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Employee profile not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting employee profile {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting employee profile",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
