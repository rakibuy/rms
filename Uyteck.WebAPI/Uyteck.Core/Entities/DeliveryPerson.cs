using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("delivery_persons")]
[Index("IsDeleted", Name = "idx_delivery_persons_is_deleted")]
[Index("BranchId", Name = "idx_delivery_persons_branch_id")]
[Index("CurrentStatus", Name = "idx_delivery_persons_current_status")]
public partial class DeliveryPerson
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    [Column("phone")]
    [StringLength(20)]
    public string Phone { get; set; } = null!;

    [Column("email")]
    [StringLength(100)]
    public string? Email { get; set; }

    /// <summary>Free-text vehicle description, e.g. "Motorcycle - DHK-1234".</summary>
    [Column("vehicle_info")]
    [StringLength(150)]
    public string? VehicleInfo { get; set; }

    /// <summary>Optional link to a User account for delivery staff who also have a login.</summary>
    [Column("user_id")]
    public int? UserId { get; set; }

    [Column("current_status")]
    [StringLength(20)]
    public string CurrentStatus { get; set; } = "AVAILABLE";

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("DeliveryPersons")]
    public virtual User? User { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("DeliveryPersons")]
    public virtual Branch Branch { get; set; } = null!;

    [InverseProperty("DeliveryPerson")]
    public virtual ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
}
