using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("branches")]
[Index("IsDeleted", Name = "idx_branches_is_deleted")]
[Index("Name", Name = "idx_branches_name")]
[Index("Name", Name = "branches_name_key", IsUnique = true)]
[Index("Code", Name = "branches_code_key", IsUnique = true)]
public partial class Branch
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    /// <summary>Short unique branch code, e.g. "DHK-01".</summary>
    [Column("code")]
    [StringLength(20)]
    public string Code { get; set; } = null!;

    [Column("address")]
    [StringLength(500)]
    public string? Address { get; set; }

    [Column("phone")]
    [StringLength(20)]
    public string? Phone { get; set; }

    [Column("email")]
    [StringLength(100)]
    public string? Email { get; set; }

    [Column("manager_user_id")]
    public int? ManagerUserId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("ManagerUserId")]
    [InverseProperty("ManagedBranches")]
    public virtual User? ManagerUser { get; set; }

    [InverseProperty("Branch")]
    public virtual ICollection<MenuItemCategory> MenuItemCategories { get; set; } = new List<MenuItemCategory>();

    [InverseProperty("Branch")]
    public virtual ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

    [InverseProperty("Branch")]
    public virtual ICollection<RestaurantTable> RestaurantTables { get; set; } = new List<RestaurantTable>();

    [InverseProperty("Branch")]
    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    [InverseProperty("Branch")]
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    [InverseProperty("Branch")]
    public virtual ICollection<Coupon> Coupons { get; set; } = new List<Coupon>();

    [InverseProperty("Branch")]
    public virtual ICollection<RawMaterial> RawMaterials { get; set; } = new List<RawMaterial>();

    [InverseProperty("Branch")]
    public virtual ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();

    [InverseProperty("Branch")]
    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    [InverseProperty("Branch")]
    public virtual ICollection<DeliveryPerson> DeliveryPersons { get; set; } = new List<DeliveryPerson>();

    [InverseProperty("Branch")]
    public virtual ICollection<EmployeeProfile> EmployeeProfiles { get; set; } = new List<EmployeeProfile>();

    [InverseProperty("Branch")]
    public virtual ICollection<Shift> Shifts { get; set; } = new List<Shift>();

    [InverseProperty("Branch")]
    public virtual ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    [InverseProperty("Branch")]
    public virtual ICollection<TaxRule> TaxRules { get; set; } = new List<TaxRule>();

    [InverseProperty("FromBranch")]
    public virtual ICollection<StockTransfer> StockTransfersFrom { get; set; } = new List<StockTransfer>();

    [InverseProperty("ToBranch")]
    public virtual ICollection<StockTransfer> StockTransfersTo { get; set; } = new List<StockTransfer>();

    [InverseProperty("Branch")]
    public virtual ICollection<Printer> Printers { get; set; } = new List<Printer>();
}
