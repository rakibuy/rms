using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("deliveries")]
[Index("OrderId", Name = "deliveries_order_id_key", IsUnique = true)]
[Index("DeliveryPersonId", Name = "idx_deliveries_delivery_person_id")]
[Index("Status", Name = "idx_deliveries_status")]
public partial class Delivery
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>One delivery per order.</summary>
    [Column("order_id")]
    public int OrderId { get; set; }

    /// <summary>Assigned later — null while PENDING.</summary>
    [Column("delivery_person_id")]
    public int? DeliveryPersonId { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "PENDING";

    /// <summary>Snapshot copied from Order.DeliveryAddress at creation time so it doesn't shift if the
    /// order record changes later.</summary>
    [Column("delivery_address")]
    [StringLength(500)]
    public string DeliveryAddress { get; set; } = null!;

    [Column("latitude", TypeName = "decimal(9,6)")]
    public decimal? Latitude { get; set; }

    [Column("longitude", TypeName = "decimal(9,6)")]
    public decimal? Longitude { get; set; }

    [Column("last_location_updated_at", TypeName = "timestamp without time zone")]
    public DateTime? LastLocationUpdatedAt { get; set; }

    [Column("delivery_charge", TypeName = "decimal(10,2)")]
    public decimal DeliveryCharge { get; set; } = 0;

    [Column("proof_of_delivery_image_url")]
    [StringLength(500)]
    public string? ProofOfDeliveryImageUrl { get; set; }

    [Column("proof_of_delivery_notes")]
    [StringLength(1000)]
    public string? ProofOfDeliveryNotes { get; set; }

    /// <summary>Only meaningful when Status = FAILED.</summary>
    [Column("failure_reason")]
    [StringLength(500)]
    public string? FailureReason { get; set; }

    [Column("assigned_at", TypeName = "timestamp without time zone")]
    public DateTime? AssignedAt { get; set; }

    [Column("picked_up_at", TypeName = "timestamp without time zone")]
    public DateTime? PickedUpAt { get; set; }

    [Column("delivered_at", TypeName = "timestamp without time zone")]
    public DateTime? DeliveredAt { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("OrderId")]
    [InverseProperty("Delivery")]
    public virtual Order Order { get; set; } = null!;

    [ForeignKey("DeliveryPersonId")]
    [InverseProperty("Deliveries")]
    public virtual DeliveryPerson? DeliveryPerson { get; set; }
}
