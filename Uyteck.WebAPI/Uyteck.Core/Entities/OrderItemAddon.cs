using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("order_item_addons")]
[Index("OrderItemId", Name = "idx_order_item_addons_order_item_id")]
public partial class OrderItemAddon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("order_item_id")]
    public int OrderItemId { get; set; }

    [Column("addon_id")]
    public int AddonId { get; set; }

    [Column("addon_name_snapshot")]
    [StringLength(100)]
    public string AddonNameSnapshot { get; set; } = null!;

    [Column("extra_price_snapshot", TypeName = "decimal(10,2)")]
    public decimal ExtraPriceSnapshot { get; set; }

    [ForeignKey("OrderItemId")]
    [InverseProperty("OrderItemAddons")]
    public virtual OrderItem OrderItem { get; set; } = null!;

    [ForeignKey("AddonId")]
    [InverseProperty("OrderItemAddons")]
    public virtual Addon Addon { get; set; } = null!;
}
