using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("menu_item_addons")]
[Index("MenuItemId", "AddonId", Name = "menu_item_addons_menu_item_id_addon_id_key", IsUnique = true)]
public partial class MenuItemAddon
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("menu_item_id")]
    public int MenuItemId { get; set; }

    [Column("addon_id")]
    public int AddonId { get; set; }

    [ForeignKey("MenuItemId")]
    [InverseProperty("MenuItemAddons")]
    public virtual MenuItem MenuItem { get; set; } = null!;

    [ForeignKey("AddonId")]
    [InverseProperty("MenuItemAddons")]
    public virtual Addon Addon { get; set; } = null!;
}
