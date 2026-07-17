using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Configuration-only record — no physical printer hardware is driven by this build.
/// PrinterService enforces "only one default per (BranchId, PrinterType)" in the service layer
/// (not a DB constraint, since IsDefault=false rows are the common case and a partial unique
/// index would need a raw migration edit).</summary>
[Table("printers")]
[Index("BranchId", Name = "idx_printers_branch_id")]
[Index("PrinterType", Name = "idx_printers_printer_type")]
[Index("IsDeleted", Name = "idx_printers_is_deleted")]
public partial class Printer
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [Column("printer_type")]
    [StringLength(20)]
    public string PrinterType { get; set; } = null!;

    /// <summary>Free text — an IP:port for network printers, or a device identifier for Bluetooth.
    /// Not validated/connected to at any point in this build.</summary>
    [Column("connection_info")]
    [StringLength(200)]
    public string? ConnectionInfo { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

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
    [InverseProperty("Printers")]
    public virtual Branch Branch { get; set; } = null!;

    [InverseProperty("Printer")]
    public virtual ICollection<PrintJob> PrintJobs { get; set; } = new List<PrintJob>();
}
