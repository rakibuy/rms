using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("order_items")]
[Index("OrderId", Name = "idx_order_items_order_id")]
[Index("KitchenStatus", Name = "idx_order_items_kitchen_status")]
public partial class OrderItem
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("menu_item_id")]
    public int MenuItemId { get; set; }

    [Column("menu_item_variant_id")]
    public int? MenuItemVariantId { get; set; }

    /// <summary>Name captured at order time — historical orders don't change if the menu item is renamed/deleted later.</summary>
    [Column("menu_item_name_snapshot")]
    [StringLength(150)]
    public string MenuItemNameSnapshot { get; set; } = null!;

    [Column("quantity")]
    public int Quantity { get; set; }

    /// <summary>Snapshot of item/variant price at order time.</summary>
    [Column("unit_price", TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; }

    /// <summary>Computed = (UnitPrice + sum of addon extra prices) * Quantity, stored (not just computed on the fly).</summary>
    [Column("line_total", TypeName = "decimal(10,2)")]
    public decimal LineTotal { get; set; }

    /// <summary>Chef instructions, e.g. "no onion".</summary>
    [Column("notes")]
    [StringLength(500)]
    public string? Notes { get; set; }

    [Column("kitchen_status")]
    [StringLength(20)]
    public string KitchenStatus { get; set; } = "NEW";

    [Column("priority")]
    [StringLength(20)]
    public string Priority { get; set; } = "NORMAL";

    [Column("preparation_time_minutes")]
    public int? PreparationTimeMinutes { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("OrderId")]
    [InverseProperty("OrderItems")]
    public virtual Order Order { get; set; } = null!;

    [ForeignKey("MenuItemId")]
    [InverseProperty("OrderItems")]
    public virtual MenuItem MenuItem { get; set; } = null!;

    [ForeignKey("MenuItemVariantId")]
    [InverseProperty("OrderItems")]
    public virtual MenuItemVariant? MenuItemVariant { get; set; }

    [InverseProperty("OrderItem")]
    public virtual ICollection<OrderItemAddon> OrderItemAddons { get; set; } = new List<OrderItemAddon>();
}
