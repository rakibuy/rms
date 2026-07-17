using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("tax_rules")]
[Index("IsDeleted", Name = "idx_tax_rules_is_deleted")]
[Index("BranchId", Name = "idx_tax_rules_branch_id")]
public partial class TaxRule
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [Column("rule_type")]
    [StringLength(20)]
    public string RuleType { get; set; } = "VAT";

    [Column("rate_percent", TypeName = "decimal(5,2)")]
    public decimal RatePercent { get; set; }

    /// <summary>Null = applies to all branches.</summary>
    [Column("branch_id")]
    public int? BranchId { get; set; }

    [Column("is_default")]
    public bool IsDefault { get; set; } = false;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("TaxRules")]
    public virtual Branch? Branch { get; set; }
}
