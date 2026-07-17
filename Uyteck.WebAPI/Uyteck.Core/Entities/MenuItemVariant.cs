using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("menu_item_variants")]
[Index("MenuItemId", Name = "idx_menu_item_variants_menu_item_id")]
public partial class MenuItemVariant
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("menu_item_id")]
    public int MenuItemId { get; set; }

    /// <summary>Free text, e.g. "Small"/"Medium"/"Large" — restaurants customize this.</summary>
    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    /// <summary>Absolute price for this variant (not an offset).</summary>
    [Column("price", TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Column("is_default")]
    public bool IsDefault { get; set; } = false;

    [Column("display_order")]
    public int DisplayOrder { get; set; } = 0;

    [ForeignKey("MenuItemId")]
    [InverseProperty("Variants")]
    public virtual MenuItem MenuItem { get; set; } = null!;

    [InverseProperty("MenuItemVariant")]
    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
