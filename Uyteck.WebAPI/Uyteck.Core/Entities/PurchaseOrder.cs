using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("purchase_orders")]
[Index("IsDeleted", Name = "idx_purchase_orders_is_deleted")]
[Index("SupplierId", Name = "idx_purchase_orders_supplier_id")]
[Index("BranchId", Name = "idx_purchase_orders_branch_id")]
[Index("Status", Name = "idx_purchase_orders_status")]
[Index("PurchaseOrderNumber", Name = "purchase_orders_number_key", IsUnique = true)]
public partial class PurchaseOrder
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Human-readable unique number, e.g. "PO-000001" — mirrors Order.OrderNumber generation.</summary>
    [Column("purchase_order_number")]
    [StringLength(30)]
    public string PurchaseOrderNumber { get; set; } = null!;

    [Column("supplier_id")]
    public int SupplierId { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "DRAFT";

    [Column("order_date", TypeName = "timestamp without time zone")]
    public DateTime OrderDate { get; set; }

    [Column("expected_delivery_date", TypeName = "timestamp without time zone")]
    public DateTime? ExpectedDeliveryDate { get; set; }

    [Column("total_amount", TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; } = 0;

    [Column("payment_status")]
    [StringLength(20)]
    public string PaymentStatus { get; set; } = "UNPAID";

    [Column("paid_amount", TypeName = "decimal(10,2)")]
    public decimal PaidAmount { get; set; } = 0;

    [Column("notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    [Column("created_by_user_id")]
    public int CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("SupplierId")]
    [InverseProperty("PurchaseOrders")]
    public virtual Supplier Supplier { get; set; } = null!;

    [ForeignKey("BranchId")]
    [InverseProperty("PurchaseOrders")]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("PurchaseOrders")]
    public virtual User CreatedByUser { get; set; } = null!;

    [InverseProperty("PurchaseOrder")]
    public virtual ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();

    [InverseProperty("PurchaseOrder")]
    public virtual ICollection<PurchaseReturn> PurchaseReturns { get; set; } = new List<PurchaseReturn>();
}
