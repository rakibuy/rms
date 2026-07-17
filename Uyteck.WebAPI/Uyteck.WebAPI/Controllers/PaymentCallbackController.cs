// ============================================
// PaymentCallbackController.cs
// Public (no-auth) callback/webhook endpoint every payment gateway redirects/POSTs back to once a
// customer completes (or abandons) a payment. Intentionally has NO [Authorize] — gateways call this
// directly, they don't have our JWT. Trust is instead established server-to-server, by always calling
// back into the gateway's own verification API (IPaymentGatewayService.VerifyPaymentAsync) rather than
// trusting whatever the redirect/webhook payload claims.
// ============================================
using Microsoft.AspNetCore.Mvc;
using Uyteck.Application.DTOs.Common;
using Uyteck.Application.Services.Interfaces;

namespace Uyteck.WebAPI.Controllers;

[ApiController]
[Route("api/public/payment-callback")]
public class PaymentCallbackController : ControllerBase
{
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly IOrderService _orderService;
    private readonly ILogger<PaymentCallbackController> _logger;

    public PaymentCallbackController(
        IPaymentGatewayService paymentGatewayService,
        IOrderService orderService,
        ILogger<PaymentCallbackController> logger)
    {
        _paymentGatewayService = paymentGatewayService;
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>
    /// Single callback endpoint per gateway. `ref` is always our own PaymentTransaction.Id (baked into the
    /// callback URL at InitiatePaymentAsync time). The gateway-specific correlation value — bKash paymentID,
    /// SSLCommerz val_id, Stripe checkout session_id, PayPal order token — arrives as its own query param
    /// depending on the gateway, so we accept all of them and let VerifyPaymentAsync pick the one it needs
    /// per gateway (falling back to `ref` itself, since PaymentGatewayService.VerifyPaymentAsync also
    /// matches on PaymentTransaction.Id as a fallback for gateways where the stored GatewayReference is
    /// what's needed rather than a fresh redirect param).
    /// </summary>
    [HttpGet("{gateway}")]
    [HttpPost("{gateway}")]
    public async Task<ActionResult<ApiResponse<object>>> HandleCallback(
        string gateway,
        [FromQuery] string? @ref,
        [FromQuery] string? paymentID,
        [FromQuery] string? val_id,
        [FromQuery] string? session_id,
        [FromQuery] string? token)
    {
        try
        {
            // Prefer the gateway's own correlation param when present (it's what VerifyPaymentAsync
            // actually needs to re-query bKash/SSLCommerz/Stripe/PayPal); otherwise fall back to our
            // own `ref` (PaymentTransaction.Id), which VerifyPaymentAsync also matches against.
            var reference = paymentID ?? val_id ?? session_id ?? token ?? @ref;

            if (string.IsNullOrWhiteSpace(reference))
            {
                return BadRequest(new ApiResponse<object> { Success = false, Message = "Missing payment reference in callback" });
            }

            var verification = await _paymentGatewayService.VerifyPaymentAsync(gateway, reference);
            if (!verification.Success)
            {
                _logger.LogWarning("Payment callback verification failed for {Gateway} ref={Reference}: {Message}", gateway, reference, verification.Message);
                return Ok(new ApiResponse<object> { Success = false, Message = verification.Message ?? "Payment verification failed" });
            }

            if (verification.IsPaid)
            {
                await _orderService.MarkGatewayPaymentPaidAsync(verification.OrderId);
                _logger.LogInformation("Payment confirmed for order {OrderId} via {Gateway}", verification.OrderId, gateway);
            }
            else
            {
                _logger.LogWarning("Payment NOT confirmed for order {OrderId} via {Gateway}: {Message}", verification.OrderId, gateway, verification.Message);
            }

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = verification.IsPaid ? "Payment confirmed" : "Payment not completed",
                Data = new { verification.OrderId, verification.IsPaid }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling payment callback for gateway {Gateway}", gateway);
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Error handling payment callback", Errors = new List<string> { ex.Message } });
        }
    }
}
