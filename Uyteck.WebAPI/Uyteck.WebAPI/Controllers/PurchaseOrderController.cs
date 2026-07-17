// ============================================
// PurchaseOrderController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.PurchaseOrder;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/purchase-orders")]
[Authorize]
public class PurchaseOrderController : ControllerBase
{
    private readonly IPurchaseOrderService _purchaseOrderService;
    private readonly ILogger<PurchaseOrderController> _logger;

    public PurchaseOrderController(IPurchaseOrderService purchaseOrderService, ILogger<PurchaseOrderController> logger)
    {
        _purchaseOrderService = purchaseOrderService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> GetById(int id)
    {
        try
        {
            var order = await _purchaseOrderService.GetByIdAsync(id);
            if (order == null)
            {
                return NotFound(new ApiResponse<PurchaseOrderDto> { Success = false, Message = "Purchase order not found" });
            }

            return Ok(new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Purchase order retrieved successfully", Data = order });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving purchase order {Id}", id);
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error retrieving purchase order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<PurchaseOrderDto>>>> GetPaged([FromBody] PurchaseOrderFilterDto filter)
    {
        try
        {
            var result = await _purchaseOrderService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<PurchaseOrderDto>> { Success = true, Message = "Purchase orders retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged purchase orders");
            return BadRequest(new ApiResponse<PagedResult<PurchaseOrderDto>>
            {
                Success = false,
                Message = "Error retrieving purchase orders",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> Create([FromBody] CreatePurchaseOrderDto dto)
    {
        try
        {
            var order = await _purchaseOrderService.CreateAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = order.Id },
                new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Purchase order created successfully", Data = order });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseOrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating purchase order");
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error creating purchase order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/submit")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> Submit(int id)
    {
        try
        {
            var order = await _purchaseOrderService.SubmitAsync(id);
            return Ok(new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Purchase order submitted successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PurchaseOrderDto> { Success = false, Message = "Purchase order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseOrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting purchase order {Id}", id);
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error submitting purchase order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/receive-goods")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> ReceiveGoods(int id, [FromBody] ReceiveGoodsDto dto)
    {
        try
        {
            var order = await _purchaseOrderService.ReceiveGoodsAsync(id, dto, CurrentUserId);
            return Ok(new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Goods received successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PurchaseOrderDto> { Success = false, Message = "Purchase order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseOrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error receiving goods for purchase order {Id}", id);
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error receiving goods",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/payments")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> RecordPayment(int id, [FromBody] RecordPurchasePaymentDto dto)
    {
        try
        {
            var order = await _purchaseOrderService.RecordPaymentAsync(id, dto);
            return Ok(new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Payment recorded successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PurchaseOrderDto> { Success = false, Message = "Purchase order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseOrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording payment for purchase order {Id}", id);
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error recording payment",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpDelete("{id}")]
    [RequirePermission(PermissionType.DELETE)]
    public async Task<ActionResult<ApiResponse<PurchaseOrderDto>>> Cancel(int id)
    {
        try
        {
            var order = await _purchaseOrderService.CancelAsync(id);
            return Ok(new ApiResponse<PurchaseOrderDto> { Success = true, Message = "Purchase order cancelled successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PurchaseOrderDto> { Success = false, Message = "Purchase order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PurchaseOrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling purchase order {Id}", id);
            return BadRequest(new ApiResponse<PurchaseOrderDto>
            {
                Success = false,
                Message = "Error cancelling purchase order",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
