// ============================================
// PurchaseReturnController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PurchaseReturn;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/purchase-returns")]
[Authorize]
public class PurchaseReturnController : ControllerBase
{
    private readonly IPurchaseReturnService _purchaseReturnService;
    private readonly ILogger<PurchaseReturnController> _logger;

    public PurchaseReturnController(IPurchaseReturnService purchaseReturnService, ILogger<PurchaseReturnController> logger)
    {
        _purchaseReturnService = purchaseReturnService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PurchaseReturnDto>>> GetById(int id)
    {
        try
        {
            var item = await _purchaseReturnService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new ApiResponse<PurchaseReturnDto> { Success = false, Message = "Purchase return not found" });
            }

            return Ok(new ApiResponse<PurchaseReturnDto> { Success = true, Message = "Purchase return retrieved successfully", Data = item });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving purchase return {Id}", id);
            return BadRequest(new ApiResponse<PurchaseReturnDto>
            {
                Success = false,
                Message = "Error retrieving purchase return",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("by-purchase-order/{purchaseOrderId}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<List<PurchaseReturnDto>>>> GetByPurchaseOrder(int purchaseOrderId)
    {
        try
        {
            var items = await _purchaseReturnService.GetByPurchaseOrderIdAsync(purchaseOrderId);
            return Ok(new ApiResponse<List<PurchaseReturnDto>> { Success = true, Message = "Purchase returns retrieved successfully", Data = items });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving purchase returns for order {PurchaseOrderId}", purchaseOrderId);
            return BadRequest(new ApiResponse<List<PurchaseReturnDto>>
            {
                Success = false,
                Message = "Error retrieving purchase returns",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<PurchaseReturnDto>>> Create([FromBody] CreatePurchaseReturnDto dto)
    {
        try
        {
            var item = await _purchaseReturnService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = item.Id },
                new ApiResponse<PurchaseReturnDto> { Success = true, Message = "Purchase return recorded successfully", Data = item });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PurchaseReturnDto> { Success = false, Message = "Purchase order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseReturnDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating purchase return");
            return BadRequest(new ApiResponse<PurchaseReturnDto>
            {
                Success = false,
                Message = "Error creating purchase return",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
