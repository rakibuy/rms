using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("leave_requests")]
[Index("EmployeeProfileId", Name = "idx_leave_requests_employee_profile_id")]
[Index("Status", Name = "idx_leave_requests_status")]
public partial class LeaveRequest
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("employee_profile_id")]
    public int EmployeeProfileId { get; set; }

    [Column("leave_type")]
    [StringLength(20)]
    public string LeaveType { get; set; } = null!;

    [Column("start_date", TypeName = "timestamp without time zone")]
    public DateTime StartDate { get; set; }

    [Column("end_date", TypeName = "timestamp without time zone")]
    public DateTime EndDate { get; set; }

    [Column("reason")]
    [StringLength(500)]
    public string? Reason { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "PENDING";

    [Column("approved_by_user_id")]
    public int? ApprovedByUserId { get; set; }

    [Column("approved_at", TypeName = "timestamp without time zone")]
    public DateTime? ApprovedAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("EmployeeProfileId")]
    [InverseProperty("LeaveRequests")]
    public virtual EmployeeProfile EmployeeProfile { get; set; } = null!;

    [ForeignKey("ApprovedByUserId")]
    [InverseProperty("ApprovedLeaveRequests")]
    public virtual User? ApprovedByUser { get; set; }
}
