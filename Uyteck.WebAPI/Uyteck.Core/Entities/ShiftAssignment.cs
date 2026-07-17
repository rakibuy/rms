using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("shift_assignments")]
[Index("EmployeeProfileId", "Date", Name = "shift_assignments_employee_date_key", IsUnique = true)]
[Index("ShiftId", Name = "idx_shift_assignments_shift_id")]
public partial class ShiftAssignment
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("employee_profile_id")]
    public int EmployeeProfileId { get; set; }

    [Column("shift_id")]
    public int ShiftId { get; set; }

    /// <summary>Only the date part matters.</summary>
    [Column("date", TypeName = "timestamp without time zone")]
    public DateTime Date { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("EmployeeProfileId")]
    [InverseProperty("ShiftAssignments")]
    public virtual EmployeeProfile EmployeeProfile { get; set; } = null!;

    [ForeignKey("ShiftId")]
    [InverseProperty("ShiftAssignments")]
    public virtual Shift Shift { get; set; } = null!;
}
