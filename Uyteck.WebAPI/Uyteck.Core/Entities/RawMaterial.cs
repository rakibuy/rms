using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("raw_materials")]
[Index("IsDeleted", Name = "idx_raw_materials_is_deleted")]
[Index("BranchId", Name = "idx_raw_materials_branch_id")]
[Index("Name", Name = "idx_raw_materials_name")]
public partial class RawMaterial
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    /// <summary>Unit of measure, e.g. "kg", "liter", "pcs".</summary>
    [Column("unit")]
    [StringLength(20)]
    public string Unit { get; set; } = null!;

    /// <summary>Maintained exclusively by StockMovement writes via RawMaterialService.ApplyStockMovementAsync —
    /// never edited directly by a form.</summary>
    [Column("current_stock", TypeName = "decimal(10,3)")]
    public decimal CurrentStock { get; set; } = 0;

    /// <summary>Triggers a low-stock alert when CurrentStock &lt;= ReorderLevel.</summary>
    [Column("reorder_level", TypeName = "decimal(10,3)")]
    public decimal ReorderLevel { get; set; } = 0;

    /// <summary>Latest known unit cost — updated on each purchase receive.</summary>
    [Column("cost_per_unit", TypeName = "decimal(10,2)")]
    public decimal CostPerUnit { get; set; } = 0;

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("RawMaterials")]
    public virtual Branch Branch { get; set; } = null!;

    [InverseProperty("RawMaterial")]
    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    [InverseProperty("RawMaterial")]
    public virtual ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = new List<PurchaseOrderItem>();

    [InverseProperty("RawMaterial")]
    public virtual ICollection<PurchaseReturn> PurchaseReturns { get; set; } = new List<PurchaseReturn>();

    [InverseProperty("RawMaterial")]
    public virtual ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();

    [InverseProperty("FromRawMaterial")]
    public virtual ICollection<StockTransfer> StockTransfers { get; set; } = new List<StockTransfer>();
}
