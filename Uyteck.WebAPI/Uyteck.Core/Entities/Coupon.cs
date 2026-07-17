using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("coupons")]
[Index("IsDeleted", Name = "idx_coupons_is_deleted")]
[Index("Code", Name = "coupons_code_key", IsUnique = true)]
public partial class Coupon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Unique, uppercase-normalized redemption code.</summary>
    [Column("code")]
    [StringLength(50)]
    public string Code { get; set; } = null!;

    [Column("description")]
    [StringLength(500)]
    public string? Description { get; set; }

    [Column("discount_type")]
    [StringLength(20)]
    public string DiscountType { get; set; } = "PERCENT";

    [Column("discount_value", TypeName = "decimal(10,2)")]
    public decimal DiscountValue { get; set; }

    [Column("min_order_amount", TypeName = "decimal(10,2)")]
    public decimal? MinOrderAmount { get; set; }

    /// <summary>Caps percent-based discounts.</summary>
    [Column("max_discount_amount", TypeName = "decimal(10,2)")]
    public decimal? MaxDiscountAmount { get; set; }

    [Column("start_date", TypeName = "timestamp without time zone")]
    public DateTime StartDate { get; set; }

    [Column("end_date", TypeName = "timestamp without time zone")]
    public DateTime EndDate { get; set; }

    /// <summary>Total redemptions allowed across all customers. Null = unlimited.</summary>
    [Column("usage_limit")]
    public int? UsageLimit { get; set; }

    [Column("usage_limit_per_customer")]
    public int? UsageLimitPerCustomer { get; set; }

    [Column("used_count")]
    public int UsedCount { get; set; } = 0;

    /// <summary>Informational/reporting field — only STANDARD/FESTIVAL get real discount-calculation support.</summary>
    [Column("promotion_type")]
    [StringLength(20)]
    public string PromotionType { get; set; } = "STANDARD";

    [Column("branch_id")]
    public int? BranchId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("Coupons")]
    public virtual Branch? Branch { get; set; }

    [InverseProperty("Coupon")]
    public virtual ICollection<CouponRedemption> CouponRedemptions { get; set; } = new List<CouponRedemption>();
}
