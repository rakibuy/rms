using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("expenses")]
[Index("IsDeleted", Name = "idx_expenses_is_deleted")]
[Index("BranchId", Name = "idx_expenses_branch_id")]
[Index("ExpenseCategoryId", Name = "idx_expenses_expense_category_id")]
[Index("Status", Name = "idx_expenses_status")]
[Index("IsRecurring", "NextRecurrenceDate", Name = "idx_expenses_recurring_next_date")]
public partial class Expense
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("expense_category_id")]
    public int ExpenseCategoryId { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("amount", TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [Column("description")]
    [StringLength(500)]
    public string? Description { get; set; }

    [Column("expense_date", TypeName = "timestamp without time zone")]
    public DateTime ExpenseDate { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "PENDING";

    [Column("approved_by_user_id")]
    public int? ApprovedByUserId { get; set; }

    [Column("approved_at", TypeName = "timestamp without time zone")]
    public DateTime? ApprovedAt { get; set; }

    [Column("is_recurring")]
    public bool IsRecurring { get; set; } = false;

    /// <summary>Only meaningful when IsRecurring = true. WEEKLY/MONTHLY/YEARLY.</summary>
    [Column("recurrence_frequency")]
    [StringLength(20)]
    public string? RecurrenceFrequency { get; set; }

    /// <summary>Next date the RecurringExpenseJob should clone this template expense. Advanced by the job itself.</summary>
    [Column("next_recurrence_date", TypeName = "timestamp without time zone")]
    public DateTime? NextRecurrenceDate { get; set; }

    [Column("created_by_user_id")]
    public int CreatedByUserId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("ExpenseCategoryId")]
    [InverseProperty("Expenses")]
    public virtual ExpenseCategory ExpenseCategory { get; set; } = null!;

    [ForeignKey("BranchId")]
    [InverseProperty("Expenses")]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey("ApprovedByUserId")]
    [InverseProperty("ApprovedExpenses")]
    public virtual User? ApprovedByUser { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("CreatedExpenses")]
    public virtual User CreatedByUser { get; set; } = null!;
}
