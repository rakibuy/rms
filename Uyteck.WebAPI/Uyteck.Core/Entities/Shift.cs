using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("shifts")]
[Index("BranchId", Name = "idx_shifts_branch_id")]
public partial class Shift
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>e.g. "Morning" / "Evening" / "Night".</summary>
    [Column("name")]
    [StringLength(50)]
    public string Name { get; set; } = null!;

    /// <summary>Plain TimeSpan column — simplest/safest representation, no TimeOnly used elsewhere in this codebase.</summary>
    [Column("start_time")]
    public TimeSpan StartTime { get; set; }

    [Column("end_time")]
    public TimeSpan EndTime { get; set; }

    /// <summary>Null = applies across all branches.</summary>
    [Column("branch_id")]
    public int? BranchId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("Shifts")]
    public virtual Branch? Branch { get; set; }

    [InverseProperty("Shift")]
    public virtual ICollection<ShiftAssignment> ShiftAssignments { get; set; } = new List<ShiftAssignment>();
}
