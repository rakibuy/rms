using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("purchase_returns")]
[Index("PurchaseOrderId", Name = "idx_purchase_returns_purchase_order_id")]
[Index("RawMaterialId", Name = "idx_purchase_returns_raw_material_id")]
public partial class PurchaseReturn
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("purchase_order_id")]
    public int PurchaseOrderId { get; set; }

    [Column("raw_material_id")]
    public int RawMaterialId { get; set; }

    [Column("quantity", TypeName = "decimal(10,3)")]
    public decimal Quantity { get; set; }

    [Column("reason")]
    [StringLength(500)]
    public string? Reason { get; set; }

    [Column("refund_amount", TypeName = "decimal(10,2)")]
    public decimal? RefundAmount { get; set; }

    [Column("return_date", TypeName = "timestamp without time zone")]
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;

    [Column("created_by_user_id")]
    public int CreatedByUserId { get; set; }

    [ForeignKey("PurchaseOrderId")]
    [InverseProperty("PurchaseReturns")]
    public virtual PurchaseOrder PurchaseOrder { get; set; } = null!;

    [ForeignKey("RawMaterialId")]
    [InverseProperty("PurchaseReturns")]
    public virtual RawMaterial RawMaterial { get; set; } = null!;

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("PurchaseReturns")]
    public virtual User CreatedByUser { get; set; } = null!;
}
