using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Inter-branch stock transfer request/approve/ship/receive workflow. Actual stock mutation
/// happens via RawMaterialService.ApplyStockMovementAsync (TRANSFER_OUT at ShipAsync, TRANSFER_IN at
/// ReceiveAsync) — this entity itself only tracks the workflow state.</summary>
[Table("stock_transfers")]
[Index("FromBranchId", Name = "idx_stock_transfers_from_branch_id")]
[Index("ToBranchId", Name = "idx_stock_transfers_to_branch_id")]
[Index("Status", Name = "idx_stock_transfers_status")]
public partial class StockTransfer
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("from_branch_id")]
    public int FromBranchId { get; set; }

    [Column("to_branch_id")]
    public int ToBranchId { get; set; }

    /// <summary>The specific RawMaterial row at the source branch being transferred.</summary>
    [Column("from_raw_material_id")]
    public int FromRawMaterialId { get; set; }

    [Column("quantity", TypeName = "decimal(10,3)")]
    public decimal Quantity { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = null!;

    [Column("requested_by_user_id")]
    public int RequestedByUserId { get; set; }

    [Column("approved_by_user_id")]
    public int? ApprovedByUserId { get; set; }

    [Column("transfer_date", TypeName = "timestamp without time zone")]
    public DateTime TransferDate { get; set; }

    [Column("received_date", TypeName = "timestamp without time zone")]
    public DateTime? ReceivedDate { get; set; }

    [Column("notes")]
    [StringLength(500)]
    public string? Notes { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("FromBranchId")]
    [InverseProperty("StockTransfersFrom")]
    public virtual Branch FromBranch { get; set; } = null!;

    [ForeignKey("ToBranchId")]
    [InverseProperty("StockTransfersTo")]
    public virtual Branch ToBranch { get; set; } = null!;

    [ForeignKey("FromRawMaterialId")]
    [InverseProperty("StockTransfers")]
    public virtual RawMaterial FromRawMaterial { get; set; } = null!;

    [ForeignKey("RequestedByUserId")]
    [InverseProperty("RequestedStockTransfers")]
    public virtual User RequestedByUser { get; set; } = null!;

    [ForeignKey("ApprovedByUserId")]
    [InverseProperty("ApprovedStockTransfers")]
    public virtual User? ApprovedByUser { get; set; }
}
