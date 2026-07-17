using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("orders")]
[Index("IsDeleted", Name = "idx_orders_is_deleted")]
[Index("BranchId", Name = "idx_orders_branch_id")]
[Index("Status", Name = "idx_orders_status")]
[Index("OrderNumber", Name = "orders_order_number_key", IsUnique = true)]
public partial class Order
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Human-readable unique order number, e.g. "ORD-000001".</summary>
    [Column("order_number")]
    [StringLength(30)]
    public string OrderNumber { get; set; } = null!;

    [Column("branch_id")]
    public int BranchId { get; set; }

    /// <summary>Set for dine-in orders.</summary>
    [Column("table_id")]
    public int? TableId { get; set; }

    /// <summary>Set when this order belongs to a registered customer (enables order history / loyalty / wallet).
    /// Null = walk-in, using the plain CustomerName/CustomerPhone strings below.</summary>
    [Column("customer_id")]
    public int? CustomerId { get; set; }

    [Column("order_type")]
    [StringLength(20)]
    public string OrderType { get; set; } = "DINE_IN";

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "DRAFT";

    [Column("customer_name")]
    [StringLength(150)]
    public string? CustomerName { get; set; }

    [Column("customer_phone")]
    [StringLength(20)]
    public string? CustomerPhone { get; set; }

    /// <summary>Only meaningful for OrderType = DELIVERY.</summary>
    [Column("delivery_address")]
    [StringLength(500)]
    public string? DeliveryAddress { get; set; }

    [Column("sub_total", TypeName = "decimal(10,2)")]
    public decimal SubTotal { get; set; }

    [Column("discount_amount", TypeName = "decimal(10,2)")]
    public decimal DiscountAmount { get; set; } = 0;

    [Column("discount_type")]
    [StringLength(20)]
    public string? DiscountType { get; set; }

    [Column("coupon_code")]
    [StringLength(50)]
    public string? CouponCode { get; set; }

    [Column("service_charge_amount", TypeName = "decimal(10,2)")]
    public decimal ServiceChargeAmount { get; set; } = 0;

    [Column("tax_amount", TypeName = "decimal(10,2)")]
    public decimal TaxAmount { get; set; } = 0;

    [Column("vat_amount", TypeName = "decimal(10,2)")]
    public decimal VatAmount { get; set; } = 0;

    [Column("tip_amount", TypeName = "decimal(10,2)")]
    public decimal TipAmount { get; set; } = 0;

    [Column("round_off_amount", TypeName = "decimal(10,2)")]
    public decimal RoundOffAmount { get; set; } = 0;

    [Column("total_amount", TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    /// <summary>Plain string, e.g. CASH/CARD/BKASH/NAGAD/ROCKET/SSLCOMMERZ/STRIPE/PAYPAL/DUE. No gateway calls yet.</summary>
    [Column("payment_method")]
    [StringLength(30)]
    public string? PaymentMethod { get; set; }

    [Column("payment_status")]
    [StringLength(20)]
    public string PaymentStatus { get; set; } = "UNPAID";

    [Column("notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Null for public/anonymous orders placed via the QR "Scan &amp; Order" flow — there is no logged-in
    /// user in that channel. Authenticated POS orders continue to always set this from the JWT.</summary>
    [Column("created_by_user_id")]
    public int? CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("Orders")]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey("TableId")]
    [InverseProperty("Orders")]
    public virtual RestaurantTable? Table { get; set; }

    [ForeignKey("CustomerId")]
    [InverseProperty("Orders")]
    public virtual Customer? Customer { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("Orders")]
    public virtual User? CreatedByUser { get; set; }

    [InverseProperty("Order")]
    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    [InverseProperty("Order")]
    public virtual ICollection<CouponRedemption> CouponRedemptions { get; set; } = new List<CouponRedemption>();

    [InverseProperty("Order")]
    public virtual Delivery? Delivery { get; set; }

    [InverseProperty("Order")]
    public virtual ICollection<PaymentTransaction> PaymentTransactions { get; set; } = new List<PaymentTransaction>();
}
