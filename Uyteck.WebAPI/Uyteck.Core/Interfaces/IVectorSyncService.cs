namespace Uyteck.Core.Interfaces;

/// <summary>
/// Keeps the vector document store in sync with the source entities.
/// Called automatically via SaveChangesAsync hook and manually via rebuild endpoint.
/// All sync operations are idempotent — they use ContentHash to skip unchanged entities.
/// </summary>
public interface IVectorSyncService
{
    /// <summary>Sync a User entity to the vector store (excludes sensitive auth fields).</summary>
    Task SyncUserAsync(int userId);

    /// <summary>Sync a Role entity to the vector store.</summary>
    Task SyncRoleAsync(int roleId);

    /// <summary>Sync a Menu entity to the vector store.</summary>
    Task SyncMenuAsync(int menuId);

    /// <summary>Sync a MenuCategory entity to the vector store.</summary>
    Task SyncMenuCategoryAsync(int categoryId);

    /// <summary>Remove a vector document when its source entity is deleted.</summary>
    Task DeleteEntityVectorAsync(string entityType, int entityId);

    /// <summary>
    /// Full rebuild: re-embed all Users, Roles, Menus, and MenuCategories.
    /// Long-running — should be called from a background task.
    /// </summary>
    Task RebuildAllVectorsAsync(CancellationToken ct = default);
}
