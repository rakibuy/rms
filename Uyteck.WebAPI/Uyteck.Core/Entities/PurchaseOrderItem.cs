using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Child of PurchaseOrder — cascade delete, no own IsDeleted, relies on parent's query filter.</summary>
[Table("purchase_order_items")]
[Index("PurchaseOrderId", Name = "idx_purchase_order_items_purchase_order_id")]
[Index("RawMaterialId", Name = "idx_purchase_order_items_raw_material_id")]
public partial class PurchaseOrderItem
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("purchase_order_id")]
    public int PurchaseOrderId { get; set; }

    [Column("raw_material_id")]
    public int RawMaterialId { get; set; }

    [Column("quantity_ordered", TypeName = "decimal(10,3)")]
    public decimal QuantityOrdered { get; set; }

    [Column("quantity_received", TypeName = "decimal(10,3)")]
    public decimal QuantityReceived { get; set; } = 0;

    [Column("unit_cost", TypeName = "decimal(10,2)")]
    public decimal UnitCost { get; set; }

    [Column("line_total", TypeName = "decimal(10,2)")]
    public decimal LineTotal { get; set; }

    [ForeignKey("PurchaseOrderId")]
    [InverseProperty("Items")]
    public virtual PurchaseOrder PurchaseOrder { get; set; } = null!;

    [ForeignKey("RawMaterialId")]
    [InverseProperty("PurchaseOrderItems")]
    public virtual RawMaterial RawMaterial { get; set; } = null!;
}
