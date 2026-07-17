using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("menu_items")]
[Index("IsDeleted", Name = "idx_menu_items_is_deleted")]
[Index("Name", Name = "idx_menu_items_name")]
[Index("CategoryId", Name = "idx_menu_items_category_id")]
public partial class MenuItem
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("name")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    [Column("description")]
    [StringLength(1000)]
    public string? Description { get; set; }

    /// <summary>Path under /uploads — saved via the shared FileController/file-manager upload.</summary>
    [Column("image_url")]
    [StringLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>Barcode/SKU — used for POS barcode-style search. Optional.</summary>
    [Column("sku")]
    [StringLength(100)]
    public string? Sku { get; set; }

    [Column("price", TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Column("cost_price", TypeName = "decimal(10,2)")]
    public decimal CostPrice { get; set; }

    [Column("tax_percent", TypeName = "decimal(5,2)")]
    public decimal TaxPercent { get; set; } = 0;

    [Column("vat_percent", TypeName = "decimal(5,2)")]
    public decimal VatPercent { get; set; } = 0;

    [Column("availability")]
    [StringLength(20)]
    public string Availability { get; set; } = "AVAILABLE";

    /// <summary>Null = available at all branches.</summary>
    [Column("branch_id")]
    public int? BranchId { get; set; }

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("CategoryId")]
    [InverseProperty("MenuItems")]
    public virtual MenuItemCategory Category { get; set; } = null!;

    [ForeignKey("BranchId")]
    [InverseProperty("MenuItems")]
    public virtual Branch? Branch { get; set; }

    [InverseProperty("MenuItem")]
    public virtual ICollection<MenuItemVariant> Variants { get; set; } = new List<MenuItemVariant>();

    [InverseProperty("MenuItem")]
    public virtual ICollection<MenuItemAddon> MenuItemAddons { get; set; } = new List<MenuItemAddon>();

    [InverseProperty("MenuItem")]
    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    [InverseProperty("MenuItem")]
    public virtual Recipe? Recipe { get; set; }
}
