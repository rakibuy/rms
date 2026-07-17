using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("recipes")]
[Index("MenuItemId", Name = "recipes_menu_item_id_key", IsUnique = true)]
public partial class Recipe
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>One recipe per menu item.</summary>
    [Column("menu_item_id")]
    public int MenuItemId { get; set; }

    [Column("preparation_time_minutes")]
    public int? PreparationTimeMinutes { get; set; }

    [Column("instructions")]
    public string? Instructions { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("MenuItemId")]
    [InverseProperty("Recipe")]
    public virtual MenuItem MenuItem { get; set; } = null!;

    [InverseProperty("Recipe")]
    public virtual ICollection<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
}
