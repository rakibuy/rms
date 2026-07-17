using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Payment;
using Uyteck.Application.Services.Implementations.PaymentGateways;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Gateway-agnostic facade — routes InitiatePaymentAsync/VerifyPaymentAsync to the right gateway client
/// (bKash Tokenized Checkout, SSLCommerz, Stripe Checkout, PayPal Orders v2) and persists a
/// PaymentTransaction row per attempt so callbacks are idempotent and auditable. Mirrors how OrderService
/// composes several single-purpose services rather than one another handling everything itself.
/// </summary>
public class PaymentGatewayService : IPaymentGatewayService
{
    public static readonly string[] SupportedGateways = { "BKASH", "SSLCOMMERZ", "STRIPE", "PAYPAL" };

    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly IConfiguration _config;
    private readonly ILogger<PaymentGatewayService> _logger;
    private readonly BkashGatewayClient _bkash;
    private readonly SslCommerzGatewayClient _sslCommerz;
    private readonly StripeGatewayClient _stripe;
    private readonly PayPalGatewayClient _payPal;

    public PaymentGatewayService(
        IDbContextAccessor dbContextAccessor,
        IConfiguration config,
        IHttpClientFactory httpClientFactory,
        ILogger<PaymentGatewayService> logger)
    {
        _dbContextAccessor = dbContextAccessor;
        _config = config;
        _logger = logger;

        // Each gateway gets its own named HttpClient (timeouts/User-Agent configured in Program.cs),
        // same pattern as WhatsAppService/SslWirelessSmsService using IHttpClientFactory.CreateClient(name).
        _bkash      = new BkashGatewayClient(httpClientFactory.CreateClient("BkashClient"), config, logger);
        _sslCommerz = new SslCommerzGatewayClient(httpClientFactory.CreateClient("SslCommerzClient"), config, logger);
        _stripe     = new StripeGatewayClient(httpClientFactory.CreateClient("StripeClient"), config, logger);
        _payPal     = new PayPalGatewayClient(httpClientFactory.CreateClient("PayPalClient"), config, logger);
    }

    public bool IsGatewaySupported(string gatewayName) =>
        SupportedGateways.Contains(gatewayName?.ToUpperInvariant());

    private string FrontendUrl => _config["App:FrontendUrl"] ?? "http://localhost:4200";
    private string ApiBaseUrl  => _config["App:ApiBaseUrl"]  ?? "https://localhost:5001";

    public async Task<InitiatePaymentResultDto> InitiatePaymentAsync(int orderId, decimal amount, string gatewayName)
    {
        var gateway = gatewayName.ToUpperInvariant();
        if (!IsGatewaySupported(gateway))
        {
            return new InitiatePaymentResultDto { Success = false, Message = $"Unsupported payment gateway: {gatewayName}" };
        }

        var db = _dbContextAccessor.GetDbContext();
        var order = await db.Set<Order>().FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null)
        {
            return new InitiatePaymentResultDto { Success = false, Message = $"Order {orderId} not found" };
        }

        var transaction = new PaymentTransaction
        {
            OrderId     = orderId,
            GatewayName = gateway,
            Amount      = amount,
            Status      = "PENDING",
            InitiatedAt = DateTime.UtcNow,
            CreatedAt   = DateTime.UtcNow,
            UpdatedAt   = DateTime.UtcNow
        };
        db.Set<PaymentTransaction>().Add(transaction);
        await db.SaveChangesAsync(); // flush to get transaction.Id for use as our own tran_id reference

        // Callback URL every gateway redirects/webhooks back to — public, no-auth (see PaymentCallbackController).
        var callbackUrl = $"{ApiBaseUrl}/api/public/payment-callback/{gateway.ToLowerInvariant()}?ref={transaction.Id}";
        var successUrl  = $"{FrontendUrl}/pay/{orderId}?status=success&ref={transaction.Id}";
        var failUrl     = $"{FrontendUrl}/pay/{orderId}?status=fail&ref={transaction.Id}";
        var cancelUrl   = $"{FrontendUrl}/pay/{orderId}?status=cancel&ref={transaction.Id}";

        InitiatePaymentResultDto result;

        switch (gateway)
        {
            case "BKASH":
            {
                var (redirectUrl, paymentId, raw) = await _bkash.CreatePaymentAsync(amount, order.OrderNumber, callbackUrl);
                result = BuildResult(redirectUrl, paymentId, raw, "bKash");
                break;
            }
            case "SSLCOMMERZ":
            {
                var (gatewayPageUrl, sessionKey, raw) = await _sslCommerz.InitSessionAsync(
                    amount, transaction.Id.ToString(), successUrl, failUrl, cancelUrl, callbackUrl,
                    order.CustomerName ?? "Guest", "guest@example.com", order.CustomerPhone ?? "01700000000",
                    order.DeliveryAddress ?? "N/A");
                result = BuildResult(gatewayPageUrl, sessionKey, raw, "SSLCommerz");
                break;
            }
            case "STRIPE":
            {
                var (sessionUrl, sessionId, raw) = await _stripe.CreateCheckoutSessionAsync(amount, "BDT", successUrl, cancelUrl, order.OrderNumber);
                result = BuildResult(sessionUrl, sessionId, raw, "Stripe");
                break;
            }
            case "PAYPAL":
            {
                var (approveUrl, payPalOrderId, raw) = await _payPal.CreateOrderAsync(amount, "USD", successUrl, cancelUrl, order.OrderNumber);
                result = BuildResult(approveUrl, payPalOrderId, raw, "PayPal");
                break;
            }
            default:
                result = new InitiatePaymentResultDto { Success = false, Message = "Unsupported gateway" };
                break;
        }

        transaction.GatewayReference = result.GatewayReference;
        transaction.RedirectUrl      = result.RedirectUrl;
        transaction.RawResponse      = TruncateForStorage(result.Message);
        if (!result.Success)
        {
            transaction.Status         = "FAILED";
            transaction.FailureReason  = result.Message;
            transaction.CompletedAt    = DateTime.UtcNow;
        }
        transaction.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return result;
    }

    public async Task<VerifyPaymentResultDto> VerifyPaymentAsync(string gatewayName, string reference)
    {
        var gateway = gatewayName.ToUpperInvariant();
        var db = _dbContextAccessor.GetDbContext();

        // reference is the gateway's own paymentID/session id/val_id/order id — we stored it as
        // GatewayReference at InitiatePaymentAsync time, so look the transaction up by that (falls back
        // to matching our own PaymentTransaction.Id in case the caller passed our ref= param instead).
        var transaction = await db.Set<PaymentTransaction>()
            .Where(t => t.GatewayName == gateway && (t.GatewayReference == reference || t.Id.ToString() == reference))
            .OrderByDescending(t => t.Id)
            .FirstOrDefaultAsync();

        if (transaction == null)
        {
            return new VerifyPaymentResultDto { Success = false, Message = $"No pending {gateway} transaction found for reference {reference}" };
        }

        // Idempotent — a repeated callback for an already-finalized transaction just returns the stored result.
        if (transaction.Status is "SUCCESS" or "FAILED")
        {
            return new VerifyPaymentResultDto
            {
                Success              = true,
                IsPaid               = transaction.Status == "SUCCESS",
                OrderId              = transaction.OrderId,
                Amount               = transaction.Amount,
                GatewayTransactionId = transaction.GatewayTransactionId,
                Message              = $"Transaction already finalized as {transaction.Status}"
            };
        }

        bool isPaid;
        string? gatewayTxnId;
        string? raw;

        switch (gateway)
        {
            case "BKASH":
            {
                var (success, trxId, rawResp) = await _bkash.ExecutePaymentAsync(transaction.GatewayReference!);
                isPaid = success; gatewayTxnId = trxId; raw = rawResp;
                break;
            }
            case "SSLCOMMERZ":
            {
                // For SSLCommerz, `reference` at callback time is val_id (passed by SSLCommerz itself in
                // the IPN/redirect query string), not our stored GatewayReference (which was sessionkey).
                var (valid, amount, bankTranId, rawResp) = await _sslCommerz.ValidateTransactionAsync(reference);
                isPaid = valid; gatewayTxnId = bankTranId; raw = rawResp;
                break;
            }
            case "STRIPE":
            {
                var (paid, paymentIntentId, rawResp) = await _stripe.GetSessionStatusAsync(transaction.GatewayReference!);
                isPaid = paid; gatewayTxnId = paymentIntentId; raw = rawResp;
                break;
            }
            case "PAYPAL":
            {
                var (completed, captureId, rawResp) = await _payPal.CaptureOrderAsync(transaction.GatewayReference!);
                isPaid = completed; gatewayTxnId = captureId; raw = rawResp;
                break;
            }
            default:
                return new VerifyPaymentResultDto { Success = false, Message = "Unsupported gateway" };
        }

        transaction.Status               = isPaid ? "SUCCESS" : "FAILED";
        transaction.GatewayTransactionId  = gatewayTxnId;
        transaction.RawResponse           = TruncateForStorage(raw);
        transaction.FailureReason         = isPaid ? null : "Gateway did not confirm a completed payment";
        transaction.CompletedAt           = DateTime.UtcNow;
        transaction.UpdatedAt             = DateTime.UtcNow;
        await db.SaveChangesAsync();

        _logger.LogInformation("Payment {Gateway} transaction {TransactionId} for order {OrderId} verified as {Status}",
            gateway, transaction.Id, transaction.OrderId, transaction.Status);

        return new VerifyPaymentResultDto
        {
            Success              = true,
            IsPaid               = isPaid,
            OrderId              = transaction.OrderId,
            Amount               = transaction.Amount,
            GatewayTransactionId = gatewayTxnId,
            Message              = isPaid ? "Payment verified successfully" : "Payment could not be verified as successful"
        };
    }

    private static InitiatePaymentResultDto BuildResult(string? redirectUrl, string? reference, string? raw, string gatewayLabel)
    {
        if (string.IsNullOrWhiteSpace(redirectUrl) || string.IsNullOrWhiteSpace(reference))
        {
            return new InitiatePaymentResultDto
            {
                Success = false,
                Message = $"{gatewayLabel} did not return a redirect URL — see logs / raw response for details. Raw: {Truncate(raw, 300)}"
            };
        }

        return new InitiatePaymentResultDto
        {
            Success          = true,
            RedirectUrl      = redirectUrl,
            GatewayReference = reference,
            Message          = $"{gatewayLabel} payment initiated — redirect the customer to RedirectUrl"
        };
    }

    private static string? TruncateForStorage(string? raw) => Truncate(raw, 4000);

    private static string? Truncate(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) ? value : (value.Length <= maxLength ? value : value[..maxLength]);
}
