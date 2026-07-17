using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("roles")]
[Index("HierarchyLevel", Name = "idx_roles_hierarchy_level")]
[Index("IsDeleted", Name = "idx_roles_is_deleted")]
[Index("Name", Name = "idx_roles_name")]
[Index("Name", Name = "roles_name_key", IsUnique = true)]
public partial class Role
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    [StringLength(50)]
    public string Name { get; set; } = null!;

    [Column("description")]
    [StringLength(500)]
    public string? Description { get; set; }

    [Column("parent_role_id")]
    public int? ParentRoleId { get; set; }

    [Column("hierarchy_level")]
    public int? HierarchyLevel { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    /// <summary>Seeded/system role — cannot be deleted.</summary>
    [Column("is_system")]
    public bool IsSystem { get; set; } = false;

    [InverseProperty("ParentRole")]
    public virtual ICollection<Role> InverseParentRole { get; set; } = new List<Role>();

    [ForeignKey("ParentRoleId")]
    [InverseProperty("InverseParentRole")]
    public virtual Role? ParentRole { get; set; }

    [InverseProperty("Role")]
    public virtual ICollection<RoleMenuPermission> RoleMenuPermissions { get; set; } = new List<RoleMenuPermission>();

    [InverseProperty("Role")]
    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
