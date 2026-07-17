using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("reservations")]
[Index("IsDeleted", Name = "idx_reservations_is_deleted")]
[Index("BranchId", Name = "idx_reservations_branch_id")]
[Index("ReservationDateTime", Name = "idx_reservations_reservation_date_time")]
public partial class Reservation
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("customer_name")]
    [StringLength(150)]
    public string CustomerName { get; set; } = null!;

    [Column("phone")]
    [StringLength(20)]
    public string Phone { get; set; } = null!;

    [Column("reservation_date_time", TypeName = "timestamp without time zone")]
    public DateTime ReservationDateTime { get; set; }

    [Column("guests")]
    public int Guests { get; set; }

    [Column("notes")]
    [StringLength(1000)]
    public string? Notes { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "PENDING";

    /// <summary>Optional pre-assigned table.</summary>
    [Column("table_id")]
    public int? TableId { get; set; }

    [Column("branch_id")]
    public int BranchId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("TableId")]
    [InverseProperty("Reservations")]
    public virtual RestaurantTable? Table { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("Reservations")]
    public virtual Branch Branch { get; set; } = null!;
}
