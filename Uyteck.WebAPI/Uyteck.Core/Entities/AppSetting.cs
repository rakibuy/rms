using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Uyteck.Core.Entities;

/// <summary>
/// Key-value based application configuration store.
/// Allows runtime configuration changes without redeployment.
/// Supports per-tenant overrides for multi-tenant scenarios.
/// </summary>
[Table("app_settings")]
[Index("SettingKey", "TenantId", Name = "app_settings_key_tenant_key", IsUnique = true)]
[Index("Category", Name = "idx_app_settings_category")]
public class AppSetting
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>Unique key name e.g. "Email:SmtpHost".</summary>
    [Column("setting_key")]
    [StringLength(200)]
    public string SettingKey { get; set; } = null!;

    /// <summary>The stored value (JSON serialised for complex types).</summary>
    [Column("setting_value")]
    public string? SettingValue { get; set; }

    /// <summary>Human-readable description of what this setting controls.</summary>
    [Column("description")]
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>Grouping category e.g. "Email", "Security", "Payment".</summary>
    [Column("category")]
    [StringLength(100)]
    public string? Category { get; set; }

    /// <summary>Tenant ID for multi-tenant isolation (null = global setting).</summary>
    [Column("tenant_id")]
    [StringLength(100)]
    public string? TenantId { get; set; }

    /// <summary>When true, the value is encrypted at rest.</summary>
    [Column("is_encrypted")]
    public bool IsEncrypted { get; set; } = false;

    /// <summary>When true, this setting cannot be changed via the API.</summary>
    [Column("is_readonly")]
    public bool IsReadonly { get; set; } = false;

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;

    [Column("created_at", TypeName = "timestamp without time zone")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("updated_at", TypeName = "timestamp without time zone")]
    public DateTime? UpdatedAt { get; set; }

    [Column("updated_by")]
    public int? UpdatedBy { get; set; }
}
