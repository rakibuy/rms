using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>Child of Recipe — cascade delete, replace-all-on-update (mirrors MenuItemVariant).</summary>
[Table("recipe_ingredients")]
[Index("RecipeId", Name = "idx_recipe_ingredients_recipe_id")]
[Index("RawMaterialId", Name = "idx_recipe_ingredients_raw_material_id")]
public partial class RecipeIngredient
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("recipe_id")]
    public int RecipeId { get; set; }

    [Column("raw_material_id")]
    public int RawMaterialId { get; set; }

    /// <summary>Amount of raw material consumed to produce ONE unit of the menu item.</summary>
    [Column("quantity", TypeName = "decimal(10,3)")]
    public decimal Quantity { get; set; }

    [ForeignKey("RecipeId")]
    [InverseProperty("Ingredients")]
    public virtual Recipe Recipe { get; set; } = null!;

    [ForeignKey("RawMaterialId")]
    [InverseProperty("RecipeIngredients")]
    public virtual RawMaterial RawMaterial { get; set; } = null!;
}
