// ============================================
// ExpenseController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Expense;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/expenses")]
[Authorize]
public class ExpenseController : ControllerBase
{
    private readonly IExpenseService _expenseService;
    private readonly ILogger<ExpenseController> _logger;

    public ExpenseController(IExpenseService expenseService, ILogger<ExpenseController> logger)
    {
        _expenseService = expenseService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> GetById(int id)
    {
        try
        {
            var item = await _expenseService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<ExpenseDto> { Success = false, Message = "Expense not found" });
            }

            return Ok(new ApiResponse<ExpenseDto> { Success = true, Message = "Expense retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense {Id}", id);
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = "Error retrieving expense", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<ExpenseDto>>>> GetPaged([FromBody] ExpenseFilterDto filter)
    {
        try
        {
            var result = await _expenseService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<ExpenseDto>> { Success = true, Message = "Expenses retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged expenses");
            return BadRequest(new ApiResponse<PagedResult<ExpenseDto>> { Success = false, Message = "Error retrieving expenses", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Create([FromBody] CreateExpenseDto dto)
    {
        try
        {
            var item = await _expenseService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<ExpenseDto> { Success = true, Message = "Expense created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense");
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = "Error creating expense", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Update(int id, [FromBody] UpdateExpenseDto dto)
    {
        try
        {
            var item = await _expenseService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<ExpenseDto> { Success = true, Message = "Expense updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ExpenseDto> { Success = false, Message = "Expense not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense {Id}", id);
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = "Error updating expense", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
    {
        try
        {
            var result = await _expenseService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Expense not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Expense deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting expense", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/approve")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Approve(int id)
    {
        try
        {
            var item = await _expenseService.ApproveAsync(id, CurrentUserId);
            return Ok(new ApiResponse<ExpenseDto> { Success = true, Message = "Expense approved successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ExpenseDto> { Success = false, Message = "Expense not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving expense {Id}", id);
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = "Error approving expense", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost("{id}/reject")]
    [RequirePermission(PermissionType.APPROVE)]
    public async Task<ActionResult<ApiResponse<ExpenseDto>>> Reject(int id)
    {
        try
        {
            var item = await _expenseService.RejectAsync(id, CurrentUserId);
            return Ok(new ApiResponse<ExpenseDto> { Success = true, Message = "Expense rejected", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ExpenseDto> { Success = false, Message = "Expense not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rejecting expense {Id}", id);
            return BadRequest(new ApiResponse<ExpenseDto> { Success = false, Message = "Error rejecting expense", Errors = new List<string> { ex.Message } });
        }
    }
}
