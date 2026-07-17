using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("attendances")]
[Index("EmployeeProfileId", "Date", Name = "attendances_employee_date_key", IsUnique = true)]
[Index("Status", Name = "idx_attendances_status")]
public partial class Attendance
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("employee_profile_id")]
    public int EmployeeProfileId { get; set; }

    /// <summary>Only the date part matters.</summary>
    [Column("date", TypeName = "timestamp without time zone")]
    public DateTime Date { get; set; }

    [Column("check_in_time", TypeName = "timestamp without time zone")]
    public DateTime? CheckInTime { get; set; }

    [Column("check_out_time", TypeName = "timestamp without time zone")]
    public DateTime? CheckOutTime { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "ABSENT";

    /// <summary>Computed on check-out = CheckOutTime - CheckInTime, in hours.</summary>
    [Column("worked_hours", TypeName = "decimal(5,2)")]
    public decimal? WorkedHours { get; set; }

    /// <summary>Computed on check-out = max(0, WorkedHours - 8).</summary>
    [Column("overtime_hours", TypeName = "decimal(5,2)")]
    public decimal OvertimeHours { get; set; } = 0;

    [Column("notes")]
    [StringLength(500)]
    public string? Notes { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("EmployeeProfileId")]
    [InverseProperty("Attendances")]
    public virtual EmployeeProfile EmployeeProfile { get; set; } = null!;
}
