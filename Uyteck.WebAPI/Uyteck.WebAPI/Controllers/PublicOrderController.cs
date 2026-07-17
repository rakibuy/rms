// ============================================
// PublicOrderController.cs
// Unauthenticated order placement for the QR "Scan & Order" flow. Rate-limited (policy: "public-order").
// This is the single channel-agnostic mechanism for any unauthenticated ordering client — a future
// mobile app / WhatsApp bot / Facebook or Google ordering integration would call this SAME API rather
// than needing its own backend, so no separate per-channel stub endpoints are built here.
// Intentionally has NO [Authorize] and NO RBAC — this is public by design.
// ============================================
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.DTOs.Public;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/public/orders")]
[EnableRateLimiting("public-order")]
public class PublicOrderController : ControllerBase
{
    private readonly IPublicOrderService _publicOrderService;
    private readonly IOrderService _orderService;
    private readonly ILogger<PublicOrderController> _logger;

    public PublicOrderController(IPublicOrderService publicOrderService, IOrderService orderService, ILogger<PublicOrderController> logger)
    {
        _publicOrderService = publicOrderService;
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>Places a public/anonymous order: creates it as a draft with no user (CreatedByUserId = null)
    /// then immediately sends it to the kitchen — there's no cashier reviewing/holding a public order.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<PublicOrderConfirmationDto>>> PlaceOrder([FromBody] PlacePublicOrderDto dto)
    {
        try
        {
            var confirmation = await _publicOrderService.PlaceOrderAsync(dto);
            return Ok(new ApiResponse<PublicOrderConfirmationDto>
            {
                Success = true,
                Message = "Order placed successfully",
                Data = confirmation
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PublicOrderConfirmationDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error placing public order");
            return BadRequest(new ApiResponse<PublicOrderConfirmationDto>
            {
                Success = false,
                Message = "Error placing order",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Lets a customer poll their own just-placed order's status. Known simplification: order ids
    /// are sequential ints, so this id is a weak de-facto access token (a curious customer could increment
    /// it to peek at another order's minimal status). Acceptable for this build — see report for reasoning;
    /// not over-engineering a per-order token system for it.</summary>
    [HttpGet("{id}/status")]
    public async Task<ActionResult<ApiResponse<PublicOrderStatusDto>>> GetStatus(int id)
    {
        try
        {
            var status = await _publicOrderService.GetStatusAsync(id);
            if (status == null)
            {
                return NotFound(new ApiResponse<PublicOrderStatusDto> { Success = false, Message = "Order not found" });
            }

            return Ok(new ApiResponse<PublicOrderStatusDto> { Success = true, Message = "Order status retrieved successfully", Data = status });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving public order status {OrderId}", id);
            return BadRequest(new ApiResponse<PublicOrderStatusDto>
            {
                Success = false,
                Message = "Error retrieving order status",
                Errors = new List<string> { ex.Message }
            });
        }
    }

    /// <summary>Phase 13 — the public /pay/:orderId page uses this to initiate a real gateway payment for
    /// an already-placed order (e.g. a QR "Scan & Pay" flow). Delegates to the same
    /// IOrderService.CheckoutAsync gateway branch the authenticated POS checkout uses, so a public gateway
    /// payment and a POS-initiated gateway payment behave identically (same PaymentTransaction audit
    /// trail, same callback finalization).</summary>
    [HttpPost("{id}/pay")]
    public async Task<ActionResult<ApiResponse<PublicInitiatePaymentResultDto>>> InitiatePayment(int id, [FromBody] PublicInitiatePaymentDto dto)
    {
        try
        {
            var order = await _orderService.CheckoutAsync(id, new Uyteck.Application.DTOs.Order.CheckoutDto { PaymentMethod = dto.Gateway });

            if (string.IsNullOrWhiteSpace(order.PaymentRedirectUrl))
            {
                return BadRequest(new ApiResponse<PublicInitiatePaymentResultDto>
                {
                    Success = false,
                    Message = "This payment method did not return a redirect — it may not be a supported gateway."
                });
            }

            return Ok(new ApiResponse<PublicInitiatePaymentResultDto>
            {
                Success = true,
                Message = "Payment initiated",
                Data = new PublicInitiatePaymentResultDto { Success = true, RedirectUrl = order.PaymentRedirectUrl }
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<PublicInitiatePaymentResultDto> { Success = false, Message = "Order not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiResponse<PublicInitiatePaymentResultDto> { Success = false, Message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initiating public payment for order {OrderId}", id);
            return BadRequest(new ApiResponse<PublicInitiatePaymentResultDto>
            {
                Success = false,
                Message = "Error initiating payment",
                Errors = new List<string> { ex.Message }
            });
        }
    }
}
