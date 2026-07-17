using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("membership_levels")]
[Index("IsDeleted", Name = "idx_membership_levels_is_deleted")]
public partial class MembershipLevel
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>e.g. "Bronze" / "Silver" / "Gold".</summary>
    [Column("name")]
    [StringLength(50)]
    public string Name { get; set; } = null!;

    [Column("min_points_required")]
    public int MinPointsRequired { get; set; } = 0;

    /// <summary>Automatic discount percent applied to members of this tier (informational for now).</summary>
    [Column("discount_percent", TypeName = "decimal(5,2)")]
    public decimal DiscountPercent { get; set; } = 0;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("display_order")]
    public int DisplayOrder { get; set; } = 0;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [InverseProperty("MembershipLevel")]
    public virtual ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
