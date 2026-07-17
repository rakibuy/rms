// ============================================
// ExpenseCategoryController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.ExpenseCategory;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/expense-categories")]
[Authorize]
public class ExpenseCategoryController : ControllerBase
{
    private readonly IExpenseCategoryService _service;
    private readonly ILogger<ExpenseCategoryController> _logger;

    public ExpenseCategoryController(IExpenseCategoryService service, ILogger<ExpenseCategoryController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> GetById(int id)
    {
        try
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = "Expense category not found" });
            }

            return Ok(new ApiResponse<ExpenseCategoryDto> { Success = true, Message = "Expense category retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense category {Id}", id);
            return BadRequest(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = "Error retrieving expense category", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpGet]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ExpenseCategoryDto>>>> GetAll()
    {
        try
        {
            var items = await _service.GetAllAsync();
            return Ok(new ApiResponse<List<ExpenseCategoryDto>> { Success = true, Message = "Expense categories retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expense categories");
            return BadRequest(new ApiResponse<List<ExpenseCategoryDto>> { Success = false, Message = "Error retrieving expense categories", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> Create([FromBody] CreateExpenseCategoryDto dto)
    {
        try
        {
            var item = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<ExpenseCategoryDto> { Success = true, Message = "Expense category created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating expense category");
            return BadRequest(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = "Error creating expense category", Errors = new List<string> { ex.Message } });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<ExpenseCategoryDto>>> Update(int id, [FromBody] CreateExpenseCategoryDto dto)
    {
        try
        {
            var item = await _service.UpdateAsync(id, dto);
            return Ok(new ApiResponse<ExpenseCategoryDto> { Success = true, Message = "Expense category updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = "Expense category not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating expense category {Id}", id);
            return BadRequest(new ApiResponse<ExpenseCategoryDto> { Success = false, Message = "Error updating expense category", Errors = new List<string> { ex.Message } });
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
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Expense category not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Expense category deleted successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting expense category {Id}", id);
            return BadRequest(new ApiResponse<bool> { Success = false, Message = "Error deleting expense category", Errors = new List<string> { ex.Message } });
        }
    }
}
