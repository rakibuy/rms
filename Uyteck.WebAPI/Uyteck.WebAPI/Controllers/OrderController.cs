// ============================================
// OrderController.cs
// ============================================
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Order;
using Uyteck.Application.Services.Interfaces;
using Uyteck.WebAPI.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ILogger<OrderController> _logger;

    public OrderController(IOrderService orderService, ILogger<OrderController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    private int CurrentUserId =>
        int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : 0;

    [HttpGet("{id}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> GetById(int id)
    {
        try
        {
            var order = await _orderService.GetByIdAsync(id);
            if (order == null)
            {
                return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
            }

            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Order retrieved successfully", Data = order });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error retrieving order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("paged")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderDto>>>> GetPaged([FromBody] OrderFilterDto filter)
    {
        try
        {
            var result = await _orderService.GetPagedAsync(filter);
            return Ok(new ApiResponse<PagedResult<OrderDto>> { Success = true, Message = "Orders retrieved successfully", Data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged orders");
            return BadRequest(new ApiResponse<PagedResult<OrderDto>>
            {
                Success = false,
                Message = "Error retrieving orders",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost]
    [RequirePermission(PermissionType.CREATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> CreateDraft([FromBody] CreateOrderDto dto)
    {
        try
        {
            var order = await _orderService.CreateDraftAsync(dto, CurrentUserId);
            return CreatedAtAction(nameof(GetById), new { id = order.Id },
                new ApiResponse<OrderDto> { Success = true, Message = "Order created", Data = order });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order");
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error creating order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPut("{id}")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateDraft(int id, [FromBody] UpdateOrderDto dto)
    {
        try
        {
            var order = await _orderService.UpdateDraftAsync(id, dto);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Order updated", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error updating order",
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
            var result = await _orderService.DeleteAsync(id);
            if (!result)
            {
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Order not found" });
            }

            return Ok(new ApiResponse<bool> { Success = true, Message = "Order cancelled successfully", Data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order {OrderId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error deleting order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/send-to-kitchen")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> SendToKitchen(int id)
    {
        try
        {
            var order = await _orderService.SendToKitchenAsync(id);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Order sent to kitchen", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending order {OrderId} to kitchen", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error sending order to kitchen",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPatch("{id}/status")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto)
    {
        try
        {
            var order = await _orderService.UpdateOrderStatusAsync(id, dto.Status);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Order status updated", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order status {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error updating order status",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPatch("{id}/items/{itemId}/kitchen-status")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> UpdateKitchenItemStatus(int id, int itemId, [FromBody] UpdateKitchenItemStatusDto dto)
    {
        try
        {
            var order = await _orderService.UpdateOrderItemKitchenStatusAsync(id, itemId, dto.Status);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Kitchen item status updated", Data = order });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating kitchen item status {ItemId} on order {OrderId}", itemId, id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error updating kitchen item status",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/checkout")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> Checkout(int id, [FromBody] CheckoutDto dto)
    {
        try
        {
            var order = await _orderService.CheckoutAsync(id, dto);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Order checked out successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking out order {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error checking out order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/split")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> SplitBill(int id, [FromBody] SplitBillDto dto)
    {
        try
        {
            var order = await _orderService.SplitBillAsync(id, dto);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Bill split successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error splitting order {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error splitting bill",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/merge")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<OrderDto>>> MergeBill(int id, [FromBody] MergeBillDto dto)
    {
        try
        {
            var order = await _orderService.MergeBillAsync(id, dto);
            return Ok(new ApiResponse<OrderDto> { Success = true, Message = "Bills merged successfully", Data = order });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<OrderDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<OrderDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error merging order {OrderId}", id);
            return BadRequest(new ApiResponse<OrderDto>
            {
                Success = false,
                Message = "Error merging bills",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("kitchen-queue/{branchId}")]
    [RequirePermission(PermissionType.READ)]
    public async Task<ActionResult<ApiResponse<KitchenQueueDto>>> GetKitchenQueue(int branchId)
    {
        try
        {
            var queue = await _orderService.GetKitchenQueueAsync(branchId);
            return Ok(new ApiResponse<KitchenQueueDto> { Success = true, Message = "Kitchen queue retrieved successfully", Data = queue });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving kitchen queue for branch {BranchId}", branchId);
            return BadRequest(new ApiResponse<KitchenQueueDto>
            {
                Success = false,
                Message = "Error retrieving kitchen queue",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpGet("{id}/receipt")]
    [RequirePermission(PermissionType.PRINT)]
    public async Task<IActionResult> GetReceipt(int id)
    {
        try
        {
            var pdfBytes = await _orderService.GenerateReceiptPdfAsync(id);
            return File(pdfBytes, "application/pdf", $"receipt-{id}.pdf");
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object> { Success = false, Message = "Order not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating receipt for order {OrderId}", id);
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Error generating receipt",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    [HttpPost("{id}/send-receipt")]
    [RequirePermission(PermissionType.UPDATE)]
    public async Task<ActionResult<ApiResponse<bool>>> SendReceipt(int id, [FromBody] SendReceiptDto dto)
    {
        try
        {
            await _orderService.SendReceiptAsync(id, dto);
            return Ok(new ApiResponse<bool> { Success = true, Message = "Receipt sent successfully", Data = true });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<bool> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending receipt for order {OrderId}", id);
            return BadRequest(new ApiResponse<bool>
            {
                Success = false,
                Message = "Error sending receipt",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
