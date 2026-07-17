namespace Uyteck.Application.DTOs.Payment;

/// <summary>Result of IPaymentGatewayService.InitiatePaymentAsync — the caller (OrderService /
/// PublicOrderController / QR payment page) redirects the customer's browser to RedirectUrl.</summary>
public class InitiatePaymentResultDto
{
    public bool    Success          { get; set; }
    public string? RedirectUrl      { get; set; }
    public string? GatewayReference { get; set; }
    public string? Message          { get; set; }
}

/// <summary>Result of IPaymentGatewayService.VerifyPaymentAsync — used by PaymentCallbackController to
/// decide how to finalize the order's PaymentStatus.</summary>
public class VerifyPaymentResultDto
{
    public bool    Success              { get; set; }
    public bool    IsPaid               { get; set; }
    public int     OrderId              { get; set; }
    public decimal Amount               { get; set; }
    public string? GatewayTransactionId { get; set; }
    public string? Message              { get; set; }
}

/// <summary>Request body for POST /api/public/payment-callback/{gateway} — shape is intentionally
/// generic; each gateway implementation extracts what it needs from Raw/query params.</summary>
public class PaymentCallbackDto
{
    /// <summary>bKash paymentID / SSLCommerz val_id / Stripe session id / PayPal order id.</summary>
    public string? Reference { get; set; }
    public string? Status    { get; set; }
}
