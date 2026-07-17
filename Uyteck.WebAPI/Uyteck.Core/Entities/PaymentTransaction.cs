using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Audit trail of one payment-gateway attempt (bKash/SSLCommerz/Stripe/PayPal) for an Order.
/// Written at InitiatePaymentAsync (PENDING) and finalized by PaymentCallbackController /
/// VerifyPaymentAsync (SUCCESS/FAILED). Order.PaymentStatus is the source of truth for the order itself;
/// this table exists so a gateway reference/transaction id can be looked up and so repeated callbacks
/// are idempotent (see PaymentGatewayService.VerifyPaymentAsync).</summary>
[Table("payment_transactions")]
[Index("OrderId", Name = "idx_payment_transactions_order_id")]
[Index("GatewayReference", Name = "idx_payment_transactions_gateway_reference")]
[Index("Status", Name = "idx_payment_transactions_status")]
public partial class PaymentTransaction
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    /// <summary>Gateway name — BKASH, SSLCOMMERZ, STRIPE, PAYPAL.</summary>
    [Column("gateway_name")]
    [StringLength(30)]
    public string GatewayName { get; set; } = null!;

    /// <summary>The gateway's own reference/session/paymentID — used to correlate the callback.</summary>
    [Column("gateway_reference")]
    [StringLength(200)]
    public string? GatewayReference { get; set; }

    /// <summary>Gateway transaction id returned once the payment is actually executed/captured.</summary>
    [Column("gateway_transaction_id")]
    [StringLength(200)]
    public string? GatewayTransactionId { get; set; }

    [Column("amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    /// <summary>PENDING → SUCCESS / FAILED / CANCELLED.</summary>
    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "PENDING";

    /// <summary>Redirect URL the customer was sent to (bKash bkashURL / SSLCommerz GatewayPageURL).</summary>
    [Column("redirect_url")]
    [StringLength(1000)]
    public string? RedirectUrl { get; set; }

    /// <summary>Raw JSON of the last gateway response, kept for troubleshooting/audit.</summary>
    [Column("raw_response")]
    public string? RawResponse { get; set; }

    [Column("failure_reason")]
    [StringLength(500)]
    public string? FailureReason { get; set; }

    [Column("initiated_at", TypeName = "timestamp without time zone")]
    public DateTime InitiatedAt { get; set; }

    [Column("completed_at", TypeName = "timestamp without time zone")]
    public DateTime? CompletedAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("OrderId")]
    [InverseProperty("PaymentTransactions")]
    public virtual Order Order { get; set; } = null!;
}
