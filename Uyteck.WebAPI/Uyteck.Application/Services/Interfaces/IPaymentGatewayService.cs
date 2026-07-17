using Uyteck.Application.DTOs.Payment;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Gateway-agnostic facade in front of the individual payment gateway clients (bKash, SSLCommerz, Stripe,
/// PayPal — see Uyteck.Application/Services/Implementations/PaymentGateways/). Mirrors the
/// IWhatsAppService/ISmsService pattern: real integration code written against each provider's documented
/// API shape, gated by an IsConfigured() check against placeholder appsettings values so it's a no-op
/// until real credentials are supplied.
/// </summary>
public interface IPaymentGatewayService
{
    /// <summary>Starts a payment for the given order at the named gateway. Writes a PENDING
    /// PaymentTransaction row and returns a redirect URL the caller sends the customer's browser to.</summary>
    Task<InitiatePaymentResultDto> InitiatePaymentAsync(int orderId, decimal amount, string gatewayName);

    /// <summary>Called from PaymentCallbackController once the gateway redirects/webhooks back. Re-queries
    /// the gateway (where the provider's API supports it — bKash executePayment / SSLCommerz validation
    /// API) to confirm the payment actually succeeded before trusting the callback.</summary>
    Task<VerifyPaymentResultDto> VerifyPaymentAsync(string gatewayName, string reference);

    /// <summary>The gateway names this service knows how to drive — used to validate PaymentMethod values
    /// that should be routed through a real gateway instead of being marked PAID immediately.</summary>
    bool IsGatewaySupported(string gatewayName);
}
