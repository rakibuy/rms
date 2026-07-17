using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Simplified single-line double-entry journal row: one Amount posted to a Debit account
/// label and a Credit account label (plain free-text, not a ChartOfAccount entity). Not editable
/// once created — journal entries are append-only, mirrors StockMovement's ledger style.</summary>
[Table("journal_entries")]
[Index("EntryDate", Name = "idx_journal_entries_entry_date")]
public partial class JournalEntry
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("entry_date", TypeName = "timestamp without time zone")]
    public DateTime EntryDate { get; set; }

    [Column("description")]
    [StringLength(500)]
    public string Description { get; set; } = null!;

    [Column("debit_account_name")]
    [StringLength(100)]
    public string DebitAccountName { get; set; } = null!;

    [Column("credit_account_name")]
    [StringLength(100)]
    public string CreditAccountName { get; set; } = null!;

    [Column("amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    /// <summary>Optional link back to the source transaction, e.g. "Order", "Expense", "PurchaseOrder".</summary>
    [Column("reference_type")]
    [StringLength(50)]
    public string? ReferenceType { get; set; }

    [Column("reference_id")]
    public int? ReferenceId { get; set; }

    [Column("created_by_user_id")]
    public int CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("JournalEntries")]
    public virtual User CreatedByUser { get; set; } = null!;
}
