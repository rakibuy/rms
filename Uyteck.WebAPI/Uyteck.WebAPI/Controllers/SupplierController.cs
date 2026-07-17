// ============================================
// SupplierController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Supplier;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/suppliers")]
[Authorize]
public class SupplierController : ControllerBase
{
    private readonly ISupplierService _supplierService;
    private readonly ILogger<SupplierController> _logger;

    public SupplierController(ISupplierService supplierService, ILogger<SupplierController> logger)
    {
        _supplierService = supplierService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> GetById(int id)
    {
        try
        {
            var supplier = await _supplierService.GetByIdAsync(id);
            if (supplier == null)
            {
                return NotFound(new ApiResponse<SupplierDto> { Success = false, Message = "Supplier not found" });
            }

            return Ok(new ApiResponse<SupplierDto> { Success = true, Message = "Supplier retrieved successfully", Data = supplier });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving supplier {Id}", id);
            return BadRequest(new ApiResponse<SupplierDto>
            {
                Success = false,
                Message = "Error retrieving supplier",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierDto>>>> GetPaged([FromBody] SupplierFilterDto filter)
    {
        try
        {
            var result = await _supplierService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<SupplierDto>> { Success = true, Message = "Suppliers retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged suppliers");
            return BadRequest(new ApiResponse<PagedResult<SupplierDto>>
            {
                Success = false,
                Message = "Error retrieving suppliers",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/due")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<SupplierDueDto>>> GetDue(int id)
    {
        try
        {
            var due = await _supplierService.GetDueAsync(id);
            return Ok(new ApiResponse<SupplierDueDto> { Success = true, Message = "Supplier due amount retrieved successfully", Data = due });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<SupplierDueDto> { Success = false, Message = "Supplier not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving due amount for supplier {Id}", id);
            return BadRequest(new ApiResponse<SupplierDueDto>
            {
                Success = false,
                Message = "Error retrieving supplier due amount",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/purchase-history")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<SupplierPurchaseHistoryItemDto>>>> GetPurchaseHistory(int id)
    {
        try
        {
            var history = await _supplierService.GetPurchaseHistoryAsync(id);
            return Ok(new ApiResponse<List<SupplierPurchaseHistoryItemDto>> { Success = true, Message = "Purchase history retrieved successfully", Data = history });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving purchase history for supplier {Id}", id);
            return BadRequest(new ApiResponse<List<SupplierPurchaseHistoryItemDto>>
            {
                Success = false,
                Message = "Error retrieving purchase history",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Create([FromBody] CreateSupplierDto dto)
    {
        try
        {
            var supplier = await _supplierService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = supplier.Id },
                new ApiResponse<SupplierDto> { Success = true, Message = "Supplier created successfully", Data = supplier });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<SupplierDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating supplier");
            return BadRequest(new ApiResponse<SupplierDto>
            {
                Success = false,
                Message = "Error creating supplier",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Update(int id, [FromBody] CreateSupplierDto dto)
    {
        try
        {
            var supplier = await _supplierService.UpdateAsync(id, dto);
            return Ok(new ApiResponse<SupplierDto> { Success = true, Message = "Supplier updated successfully", Data = supplier });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<SupplierDto> { Success = false, Message = "Supplier not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<SupplierDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating supplier {Id}", id);
            return BadRequest(new ApiResponse<SupplierDto>
            {
                Success = false,
                Message = "Error updating supplier",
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
            var result = await _supplierService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Supplier not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Supplier deleted successfully", Data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting supplier {Id}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting supplier",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
