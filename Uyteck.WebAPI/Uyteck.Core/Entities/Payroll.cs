using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("payrolls")]
[Index("EmployeeProfileId", "PeriodMonth", "PeriodYear", Name = "payrolls_employee_period_key", IsUnique = true)]
[Index("Status", Name = "idx_payrolls_status")]
public partial class Payroll
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("employee_profile_id")]
    public int EmployeeProfileId { get; set; }

    [Column("period_month")]
    public int PeriodMonth { get; set; }

    [Column("period_year")]
    public int PeriodYear { get; set; }

    /// <summary>Snapshot of EmployeeProfile.BasicSalary at generation time.</summary>
    [Column("basic_salary", TypeName = "decimal(10,2)")]
    public decimal BasicSalary { get; set; }

    [Column("overtime_amount", TypeName = "decimal(10,2)")]
    public decimal OvertimeAmount { get; set; } = 0;

    [Column("deductions", TypeName = "decimal(10,2)")]
    public decimal Deductions { get; set; } = 0;

    [Column("bonus", TypeName = "decimal(10,2)")]
    public decimal Bonus { get; set; } = 0;

    /// <summary>Computed = BasicSalary - Deductions + OvertimeAmount + Bonus.</summary>
    [Column("net_salary", TypeName = "decimal(10,2)")]
    public decimal NetSalary { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "DRAFT";

    [Column("paid_at", TypeName = "timestamp without time zone")]
    public DateTime? PaidAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("EmployeeProfileId")]
    [InverseProperty("Payrolls")]
    public virtual EmployeeProfile EmployeeProfile { get; set; } = null!;
}
