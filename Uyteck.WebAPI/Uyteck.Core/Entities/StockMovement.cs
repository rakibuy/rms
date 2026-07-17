using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Append-only inventory ledger — rows are never updated/deleted, only inserted.
/// RawMaterial.CurrentStock is always mutated in lock-step with a new row here (see
/// RawMaterialService.ApplyStockMovementAsync — the single source of truth for stock changes).</summary>
[Table("stock_movements")]
[Index("RawMaterialId", Name = "idx_stock_movements_raw_material_id")]
[Index("BranchId", Name = "idx_stock_movements_branch_id")]
[Index("MovementType", Name = "idx_stock_movements_movement_type")]
[Index("ExpiryDate", Name = "idx_stock_movements_expiry_date")]
public partial class StockMovement
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("raw_material_id")]
    public int RawMaterialId { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("movement_type")]
    [StringLength(20)]
    public string MovementType { get; set; } = null!;

    /// <summary>Always a positive magnitude — the service layer decides sign/effect on
    /// RawMaterial.CurrentStock based on MovementType (OPENING/PURCHASE increase,
    /// CONSUMPTION/RETURN decrease, ADJUSTMENT uses IsIncrease).</summary>
    [Column("quantity", TypeName = "decimal(10,3)")]
    public decimal Quantity { get; set; }

    /// <summary>Only meaningful for MovementType = ADJUSTMENT — whether this correction increases
    /// or decreases stock.</summary>
    [Column("is_increase")]
    public bool? IsIncrease { get; set; }

    /// <summary>Only meaningful for MovementType = PURCHASE.</summary>
    [Column("unit_cost", TypeName = "decimal(10,2)")]
    public decimal? UnitCost { get; set; }

    /// <summary>Only meaningful for MovementType = PURCHASE — used for the expiry alert.</summary>
    [Column("expiry_date", TypeName = "timestamp without time zone")]
    public DateTime? ExpiryDate { get; set; }

    /// <summary>e.g. "PurchaseOrder" / "Order" / "Manual".</summary>
    [Column("reference_type")]
    [StringLength(50)]
    public string? ReferenceType { get; set; }

    [Column("reference_id")]
    public int? ReferenceId { get; set; }

    [Column("notes")]
    [StringLength(500)]
    public string? Notes { get; set; }

    [Column("created_by_user_id")]
    public int CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("RawMaterialId")]
    [InverseProperty("StockMovements")]
    public virtual RawMaterial RawMaterial { get; set; } = null!;

    [ForeignKey("BranchId")]
    [InverseProperty("StockMovements")]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("StockMovements")]
    public virtual User CreatedByUser { get; set; } = null!;
}
