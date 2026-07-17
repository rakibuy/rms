using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("menus")]
[Index("DisplayOrder", Name = "idx_menus_display_order")]
[Index("Level", Name = "idx_menus_level")]
[Index("ParentMenuId", Name = "idx_menus_parent_menu_id")]
public partial class Menu
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("title")]
    [StringLength(100)]
    public string Title { get; set; } = null!;

    [Column("url")]
    [StringLength(500)]
    public string? Url { get; set; }

    [Column("icon")]
    [StringLength(100)]
    public string? Icon { get; set; }

    [Column("menu_type")]
    [StringLength(20)]
    public string? MenuType { get; set; }

    [Column("parent_menu_id")]
    public int? ParentMenuId { get; set; }

    [Column("level")]
    public int? Level { get; set; }

    [Column("display_order")]
    public int? DisplayOrder { get; set; }

    [Column("is_active")]
    public bool? IsActive { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    /// <summary>Seeded/system menu — cannot be deleted.</summary>
    [Column("is_system")]
    public bool IsSystem { get; set; } = false;

    [Column("category_id")]
    public int? CategoryId { get; set; }

    [InverseProperty("ParentMenu")]
    public virtual ICollection<Menu> InverseParentMenu { get; set; } = new List<Menu>();

    [ForeignKey("ParentMenuId")]
    [InverseProperty("InverseParentMenu")]
    public virtual Menu? ParentMenu { get; set; }

    [ForeignKey("CategoryId")]
    [InverseProperty("Menus")]
    public virtual MenuCategory? Category { get; set; }

    [InverseProperty("Menu")]
    public virtual ICollection<RoleMenuPermission> RoleMenuPermissions { get; set; } = new List<RoleMenuPermission>();
}
