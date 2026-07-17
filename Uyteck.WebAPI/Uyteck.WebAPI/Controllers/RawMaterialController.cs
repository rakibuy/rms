// ============================================
// RawMaterialController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.RawMaterial;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/raw-materials")]
[Authorize]
public class RawMaterialController : ControllerBase
{
    private readonly IRawMaterialService _rawMaterialService;
    private readonly ILogger<RawMaterialController> _logger;

    public RawMaterialController(IRawMaterialService rawMaterialService, ILogger<RawMaterialController> logger)
    {
        _rawMaterialService = rawMaterialService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<RawMaterialDto>>> GetById(int id)
    {
        try
        {
            var item = await _rawMaterialService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<RawMaterialDto> { Success = false, Message = "Raw material not found" });
            }

            return Ok(new ApiResponse<RawMaterialDto> { Success = true, Message = "Raw material retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving raw material {Id}", id);
            return BadRequest(new ApiResponse<RawMaterialDto>
            {
                Success = false,
                Message = "Error retrieving raw material",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<RawMaterialDto>>>> GetPaged([FromBody] RawMaterialFilterDto filter)
    {
        try
        {
            var result = await _rawMaterialService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<RawMaterialDto>> { Success = true, Message = "Raw materials retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged raw materials");
            return BadRequest(new ApiResponse<PagedResult<RawMaterialDto>>
            {
                Success = false,
                Message = "Error retrieving raw materials",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("low-stock")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<RawMaterialDto>>>> GetLowStock([FromQuery] int? branchId)
    {
        try
        {
            var items = await _rawMaterialService.GetLowStockAsync(branchId);
            return Ok(new ApiResponse<List<RawMaterialDto>> { Success = true, Message = "Low stock raw materials retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving low stock raw materials");
            return BadRequest(new ApiResponse<List<RawMaterialDto>>
            {
                Success = false,
                Message = "Error retrieving low stock raw materials",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("expiring")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<ExpiringBatchDto>>>> GetExpiring([FromQuery] int? branchId, [FromQuery] int daysAhead = 7)
    {
        try
        {
            var items = await _rawMaterialService.GetExpiringAsync(branchId, daysAhead);
            return Ok(new ApiResponse<List<ExpiringBatchDto>> { Success = true, Message = "Expiring batches retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving expiring batches");
            return BadRequest(new ApiResponse<List<ExpiringBatchDto>>
            {
                Success = false,
                Message = "Error retrieving expiring batches",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<RawMaterialDto>>> Create([FromBody] CreateRawMaterialDto dto)
    {
        try
        {
            var item = await _rawMaterialService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<RawMaterialDto> { Success = true, Message = "Raw material created successfully", Data = item });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RawMaterialDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating raw material");
            return BadRequest(new ApiResponse<RawMaterialDto>
            {
                Success = false,
                Message = "Error creating raw material",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RawMaterialDto>>> Update(int id, [FromBody] CreateRawMaterialDto dto)
    {
        try
        {
            var item = await _rawMaterialService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<RawMaterialDto> { Success = true, Message = "Raw material updated successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<RawMaterialDto> { Success = false, Message = "Raw material not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RawMaterialDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating raw material {Id}", id);
            return BadRequest(new ApiResponse<RawMaterialDto>
            {
                Success = false,
                Message = "Error updating raw material",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/adjust-stock")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<RawMaterialDto>>> AdjustStock(int id, [FromBody] StockAdjustmentDto dto)
    {
        try
        {
            var item = await _rawMaterialService.RecordAdjustmentAsync(id, dto, CurrentUserId);
            return Ok(new ApiResponse<RawMaterialDto> { Success = true, Message = "Stock adjustment recorded successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<RawMaterialDto> { Success = false, Message = "Raw material not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<RawMaterialDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adjusting stock for raw material {Id}", id);
            return BadRequest(new ApiResponse<RawMaterialDto>
            {
                Success = false,
                Message = "Error adjusting stock",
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
            var result = await _rawMaterialService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Raw material not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Raw material deleted successfully", Data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting raw material {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting raw material",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
