using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("customers")]
[Index("IsDeleted", Name = "idx_customers_is_deleted")]
[Index("Phone", Name = "customers_phone_key", IsUnique = true)]
public partial class Customer
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    [Column("phone")]
    [StringLength(20)]
    public string Phone { get; set; } = null!;

    [Column("email")]
    [StringLength(150)]
    public string? Email { get; set; }

    [Column("address")]
    [StringLength(500)]
    public string? Address { get; set; }

    [Column("birthday", TypeName = "timestamp without time zone")]
    public DateTime? Birthday { get; set; }

    [Column("anniversary", TypeName = "timestamp without time zone")]
    public DateTime? Anniversary { get; set; }

    [Column("loyalty_points")]
    public int LoyaltyPoints { get; set; } = 0;

    [Column("wallet_balance", TypeName = "decimal(10,2)")]
    public decimal WalletBalance { get; set; } = 0;

    [Column("membership_level_id")]
    public int? MembershipLevelId { get; set; }

    /// <summary>Self-referencing FK — the customer who referred this customer (for referral bonuses).</summary>
    [Column("referred_by_customer_id")]
    public int? ReferredByCustomerId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("MembershipLevelId")]
    [InverseProperty("Customers")]
    public virtual MembershipLevel? MembershipLevel { get; set; }

    [ForeignKey("ReferredByCustomerId")]
    [InverseProperty("ReferredCustomers")]
    public virtual Customer? ReferredByCustomer { get; set; }

    [InverseProperty("ReferredByCustomer")]
    public virtual ICollection<Customer> ReferredCustomers { get; set; } = new List<Customer>();

    [InverseProperty("Customer")]
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    [InverseProperty("Customer")]
    public virtual ICollection<CouponRedemption> CouponRedemptions { get; set; } = new List<CouponRedemption>();
}
