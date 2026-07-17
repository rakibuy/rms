// ============================================
// PayrollController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Payroll;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/payroll")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _payrollService;
    private readonly ILogger<PayrollController> _logger;

    public PayrollController(IPayrollService payrollService, ILogger<PayrollController> logger)
    {
        _payrollService = payrollService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PayrollDto>>> GetById(int id)
    {
        try
        {
            var item = await _payrollService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<PayrollDto> { Success = false, Message = "Payroll record not found" });
            }

            return Ok(new ApiResponse<PayrollDto> { Success = true, Message = "Payroll retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payroll {Id}", id);
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = "Error retrieving payroll", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<PayrollDto>>>> GetPaged([FromBody] PayrollFilterDto filter)
    {
        try
        {
            var result = await _payrollService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<PayrollDto>> { Success = true, Message = "Payroll retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged payroll");
            return BadRequest(new ApiResponse<PagedResult<PayrollDto>> { Success = false, Message = "Error retrieving payroll", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("generate")]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<GeneratePayrollResultDto>>> Generate([FromBody] GeneratePayrollDto dto)
    {
        try
        {
            var result = await _payrollService.GenerateAsync(dto);
            return Ok(new ApiResponse<GeneratePayrollResultDto>
            {
                Success = true,
                Message = $"Payroll generated: {result.GeneratedCount} created, {result.SkippedCount} already existed",
                Data = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<GeneratePayrollResultDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating payroll");
            return BadRequest(new ApiResponse<GeneratePayrollResultDto> { Success = false, Message = "Error generating payroll", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/approve")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<PayrollDto>>> Approve(int id)
    {
        try
        {
            var item = await _payrollService.ApproveAsync(id);
            return Ok(new ApiResponse<PayrollDto> { Success = true, Message = "Payroll approved successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PayrollDto> { Success = false, Message = "Payroll record not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving payroll {Id}", id);
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = "Error approving payroll", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/mark-paid")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PayrollDto>>> MarkPaid(int id)
    {
        try
        {
            var item = await _payrollService.MarkPaidAsync(id);
            return Ok(new ApiResponse<PayrollDto> { Success = true, Message = "Payroll marked as paid", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PayrollDto> { Success = false, Message = "Payroll record not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking payroll {Id} as paid", id);
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = "Error marking payroll as paid", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}/adjust")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PayrollDto>>> Adjust(int id, [FromBody] AdjustPayrollDto dto)
    {
        try
        {
            var item = await _payrollService.AdjustAsync(id, dto);
            return Ok(new ApiResponse<PayrollDto> { Success = true, Message = "Payroll adjusted successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PayrollDto> { Success = false, Message = "Payroll record not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adjusting payroll {Id}", id);
            return BadRequest(new ApiResponse<PayrollDto> { Success = false, Message = "Error adjusting payroll", Errors = new List<string> { ex.Message } });
        }
    }
}
