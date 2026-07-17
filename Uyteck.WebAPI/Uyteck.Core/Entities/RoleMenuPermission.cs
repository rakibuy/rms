using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

[Table("role_menu_permissions")]
[Index("IsDeleted", Name = "idx_rmp_is_deleted")]
[Index("RoleId", Name = "idx_rmp_role_id")]
[Index("RoleId", "MenuId", "PermissionType", Name = "role_menu_permissions_role_id_menu_id_permission_type_key", IsUnique = true)]
public partial class RoleMenuPermission
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("role_id")]
    public int RoleId { get; set; }

    [Column("menu_id")]
    public int MenuId { get; set; }

    [Column("permission_type")]
    [StringLength(20)]
    public string PermissionType { get; set; } = null!;

    [Column("granted_at", TypeName = "timestamp without time zone")]
    public DateTime? GrantedAt { get; set; }

    [Column("granted_by")]
    public int? GrantedBy { get; set; }

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("is_deleted")]
    public bool? IsDeleted { get; set; }

    [ForeignKey("GrantedBy")]
    [InverseProperty("RoleMenuPermissions")]
    public virtual User? GrantedByNavigation { get; set; }

    [ForeignKey("MenuId")]
    [InverseProperty("RoleMenuPermissions")]
    public virtual Menu Menu { get; set; } = null!;

    [ForeignKey("RoleId")]
    [InverseProperty("RoleMenuPermissions")]
    public virtual Role Role { get; set; } = null!;
}
