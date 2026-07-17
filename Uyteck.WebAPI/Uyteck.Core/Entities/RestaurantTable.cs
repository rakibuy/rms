using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("restaurant_tables")]
[Index("IsDeleted", Name = "idx_restaurant_tables_is_deleted")]
[Index("BranchId", Name = "idx_restaurant_tables_branch_id")]
[Index("TableNumber", "BranchId", Name = "restaurant_tables_table_number_branch_id_key", IsUnique = true)]
public partial class RestaurantTable
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("table_number")]
    [StringLength(20)]
    public string TableNumber { get; set; } = null!;

    [Column("capacity")]
    public int Capacity { get; set; }

    [Column("floor")]
    [StringLength(50)]
    public string? Floor { get; set; }

    [Column("area")]
    [StringLength(50)]
    public string? Area { get; set; }

    [Column("status")]
    [StringLength(20)]
    public string Status { get; set; } = "AVAILABLE";

    [Column("branch_id")]
    public int BranchId { get; set; }

    /// <summary>When set, this table has been merged into the target table (used to implement table merging).</summary>
    [Column("merged_into_table_id")]
    public int? MergedIntoTableId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("RestaurantTables")]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey("MergedIntoTableId")]
    [InverseProperty("MergedFromTables")]
    public virtual RestaurantTable? MergedIntoTable { get; set; }

    [InverseProperty("MergedIntoTable")]
    public virtual ICollection<RestaurantTable> MergedFromTables { get; set; } = new List<RestaurantTable>();

    [InverseProperty("Table")]
    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    [InverseProperty("Table")]
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
