using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("coupon_redemptions")]
[Index("CouponId", Name = "idx_coupon_redemptions_coupon_id")]
[Index("OrderId", Name = "idx_coupon_redemptions_order_id")]
public partial class CouponRedemption
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("coupon_id")]
    public int CouponId { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("customer_id")]
    public int? CustomerId { get; set; }

    [Column("discount_applied", TypeName = "decimal(10,2)")]
    public decimal DiscountApplied { get; set; }

    [Column("redeemed_at", TypeName = "timestamp without time zone")]
    public DateTime RedeemedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("CouponId")]
    [InverseProperty("CouponRedemptions")]
    public virtual Coupon Coupon { get; set; } = null!;

    [ForeignKey("OrderId")]
    [InverseProperty("CouponRedemptions")]
    public virtual Order Order { get; set; } = null!;

    [ForeignKey("CustomerId")]
    [InverseProperty("CouponRedemptions")]
    public virtual Customer? Customer { get; set; }
}
