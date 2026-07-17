using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Allow-list / block-list rule evaluated by IpRestrictionMiddleware on every request.
/// The middleware is OFF by default — it only enforces anything once at least one IsActive row exists,
/// so an empty table (the default state) never locks anyone out of this dev environment.</summary>
[Table("ip_restriction_rules")]
[Index("IsActive", Name = "idx_ip_restriction_rules_is_active")]
public partial class IpRestrictionRule
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>A single IP ("203.0.113.5") or CIDR block ("203.0.113.0/24"). IPv4 and IPv6 supported.</summary>
    [Column("ip_address_or_cidr")]
    [StringLength(64)]
    public string IpAddressOrCidr { get; set; } = null!;

    /// <summary>true = allow-list entry, false = block-list entry.</summary>
    [Column("is_allowed")]
    public bool IsAllowed { get; set; }

    [Column("description")]
    [StringLength(200)]
    public string? Description { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }
}
