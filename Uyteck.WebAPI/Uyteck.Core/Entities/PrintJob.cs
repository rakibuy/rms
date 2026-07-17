using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Audit/queue record only — there is no physical printer hardware in this environment, so
/// "Status = SENT" means "successfully queued/logged", not "physically printed". See
/// PrintJobService.CreateJobAsync for the honest documentation of this simplification.
/// No IsDeleted/query filter — append-only audit trail, mirrors JournalEntry.</summary>
[Table("print_jobs")]
[Index("PrinterId", Name = "idx_print_jobs_printer_id")]
[Index("ReferenceType", "ReferenceId", Name = "idx_print_jobs_reference")]
[Index("Status", Name = "idx_print_jobs_status")]
public partial class PrintJob
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Nullable — a job may be created before a printer is configured/assigned for that
    /// branch+document type, in which case it's logged as unrouted rather than blocking the caller.</summary>
    [Column("printer_id")]
    public int? PrinterId { get; set; }

    [Column("document_type")]
    [StringLength(20)]
    public string DocumentType { get; set; } = null!;

    /// <summary>e.g. "Order".</summary>
    [Column("reference_type")]
    [StringLength(50)]
    public string ReferenceType { get; set; } = null!;

    [Column("reference_id")]
    public int ReferenceId { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = null!;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("PrinterId")]
    [InverseProperty("PrintJobs")]
    public virtual Printer? Printer { get; set; }
}
