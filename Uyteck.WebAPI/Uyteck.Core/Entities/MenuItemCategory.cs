using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("menu_item_categories")]
[Index("IsDeleted", Name = "idx_menu_item_categories_is_deleted")]
[Index("Name", Name = "idx_menu_item_categories_name")]
public partial class MenuItemCategory
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(100)]
    public string Name { get; set; } = null!;

    [Column("description")]
    [StringLength(500)]
    public string? Description { get; set; }

    [Column("display_order")]
    public int DisplayOrder { get; set; } = 0;

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    /// <summary>Null = available at all branches.</summary>
    [Column("branch_id")]
    public int? BranchId { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("BranchId")]
    [InverseProperty("MenuItemCategories")]
    public virtual Branch? Branch { get; set; }

    [InverseProperty("Category")]
    public virtual ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
}
