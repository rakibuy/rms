using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("users")]
[Index("Email", Name = "idx_users_email")]
[Index("IsDeleted", Name = "idx_users_is_deleted")]
[Index("Username", Name = "idx_users_username")]
[Index("Email", Name = "users_email_key", IsUnique = true)]
[Index("Username", Name = "users_username_key", IsUnique = true)]
public partial class User
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("username")]
    [StringLength(50)]
    public string Username { get; set; } = null!;

    [Column("email")]
    [StringLength(100)]
    public string Email { get; set; } = null!;

    [Column("password_hash")]
    public string PasswordHash { get; set; } = null!;

    [Column("first_name")]
    [StringLength(50)]
    public string? FirstName { get; set; }

    [Column("last_name")]
    [StringLength(50)]
    public string? LastName { get; set; }

    [Column("is_active")]
    public bool? IsActive { get; set; }

    [Column("last_login_at", TypeName = "timestamp without time zone")]
    public DateTime? LastLoginAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [Column("country_code")]
    [StringLength(2)]
    public string? CountryCode { get; set; }

    [Column("language_code")]
    [StringLength(2)]
    public string? LanguageCode { get; set; }

    /// <summary>Google OAuth subject ID (null for password-based accounts)</summary>
    [Column("google_id")]
    [StringLength(255)]
    public string? GoogleId { get; set; }

    /// <summary>Avatar URL from Google or other OAuth provider</summary>
    [Column("avatar_url")]
    [StringLength(500)]
    public string? AvatarUrl { get; set; }

    /// <summary>Seeded/system account — cannot be deleted.</summary>
    [Column("is_system")]
    public bool IsSystem { get; set; } = false;

    [InverseProperty("User")]
    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    [InverseProperty("ManagerUser")]
    public virtual ICollection<Branch> ManagedBranches { get; set; } = new List<Branch>();


    [InverseProperty("GrantedByNavigation")]
    public virtual ICollection<RoleMenuPermission> RoleMenuPermissions { get; set; } = new List<RoleMenuPermission>();

    
    [InverseProperty("AssignedByNavigation")]
    public virtual ICollection<UserRole> UserRoleAssignedByNavigations { get; set; } = new List<UserRole>();

    [InverseProperty("User")]
    public virtual ICollection<UserRole> UserRoleUsers { get; set; } = new List<UserRole>();

    [InverseProperty("User")]
    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<PurchaseReturn> PurchaseReturns { get; set; } = new List<PurchaseReturn>();

    [InverseProperty("User")]
    public virtual ICollection<DeliveryPerson> DeliveryPersons { get; set; } = new List<DeliveryPerson>();

    /// <summary>One HR profile per user account.</summary>
    [InverseProperty("User")]
    public virtual EmployeeProfile? EmployeeProfile { get; set; }

    [InverseProperty("ApprovedByUser")]
    public virtual ICollection<LeaveRequest> ApprovedLeaveRequests { get; set; } = new List<LeaveRequest>();

    [InverseProperty("ApprovedByUser")]
    public virtual ICollection<Expense> ApprovedExpenses { get; set; } = new List<Expense>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<Expense> CreatedExpenses { get; set; } = new List<Expense>();

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    [InverseProperty("RequestedByUser")]
    public virtual ICollection<StockTransfer> RequestedStockTransfers { get; set; } = new List<StockTransfer>();

    [InverseProperty("ApprovedByUser")]
    public virtual ICollection<StockTransfer> ApprovedStockTransfers { get; set; } = new List<StockTransfer>();
}
