using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("employee_profiles")]
[Index("IsDeleted", Name = "idx_employee_profiles_is_deleted")]
[Index("BranchId", Name = "idx_employee_profiles_branch_id")]
[Index("UserId", Name = "employee_profiles_user_id_key", IsUnique = true)]
[Index("EmployeeCode", Name = "employee_profiles_employee_code_key", IsUnique = true)]
public partial class EmployeeProfile
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>One HR profile per user account.</summary>
    [Column("user_id")]
    public int UserId { get; set; }

    /// <summary>Human-readable unique code, e.g. "EMP-0001" — mirrors Order.OrderNumber generation.</summary>
    [Column("employee_code")]
    [StringLength(20)]
    public string EmployeeCode { get; set; } = null!;

    [Column("joining_date", TypeName = "timestamp without time zone")]
    public DateTime JoiningDate { get; set; }

    /// <summary>Informational job title, e.g. "Head Chef" — separate from the Role which drives permissions.</summary>
    [Column("designation")]
    [StringLength(100)]
    public string Designation { get; set; } = null!;

    [Column("basic_salary", TypeName = "decimal(10,2)")]
    public decimal BasicSalary { get; set; }

    /// <summary>Used for overtime calculation. Falls back to a BasicSalary-derived rate when null.</summary>
    [Column("hourly_rate", TypeName = "decimal(10,2)")]
    public decimal? HourlyRate { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("emergency_contact_name")]
    [StringLength(150)]
    public string? EmergencyContactName { get; set; }

    [Column("emergency_contact_phone")]
    [StringLength(20)]
    public string? EmergencyContactPhone { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("EmployeeProfile")]
    public virtual User User { get; set; } = null!;

    [ForeignKey("BranchId")]
    [InverseProperty("EmployeeProfiles")]
    public virtual Branch Branch { get; set; } = null!;

    [InverseProperty("EmployeeProfile")]
    public virtual ICollection<ShiftAssignment> ShiftAssignments { get; set; } = new List<ShiftAssignment>();

    [InverseProperty("EmployeeProfile")]
    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    [InverseProperty("EmployeeProfile")]
    public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();

    [InverseProperty("EmployeeProfile")]
    public virtual ICollection<Payroll> Payrolls { get; set; } = new List<Payroll>();
}
