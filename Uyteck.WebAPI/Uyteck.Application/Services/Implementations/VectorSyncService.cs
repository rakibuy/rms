using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Builds content strings from domain entities and syncs them to the vector store.
/// Content strings are crafted for semantic search relevance.
/// Sensitive fields (passwords, tokens, auth codes) are NEVER included.
/// </summary>
public class VectorSyncService : IVectorSyncService
{
    private readonly IDbContextAccessor _dbAccessor;
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchService _vectorSearchService;
    private readonly ILogger<VectorSyncService> _logger;

    public VectorSyncService(
        IDbContextAccessor dbAccessor,
        IEmbeddingService embeddingService,
        IVectorSearchService vectorSearchService,
        ILogger<VectorSyncService> logger)
    {
        _dbAccessor = dbAccessor;
        _embeddingService = embeddingService;
        _vectorSearchService = vectorSearchService;
        _logger = logger;
    }

    // ─── Entity Type Constants ────────────────────────────────────────────────
    public const string UserType = "User";
    public const string RoleType = "Role";
    public const string MenuType = "Menu";
    public const string MenuCategoryType = "MenuCategory";

    /// <inheritdoc />
    public async Task SyncUserAsync(int userId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var user = await ctx.Set<User>()
            .Include(u => u.UserRoleUsers.Where(ur => ur.IsDeleted == false))
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsDeleted == false);

        if (user == null)
        {
            await _vectorSearchService.DeleteDocumentAsync(UserType, userId);
            return;
        }

        // Build content string (NO sensitive fields: PasswordHash, tokens, etc.)
        var roles = user.UserRoleUsers
            .Where(ur => ur.Role != null)
            .Select(ur => ur.Role.Name)
            .ToList();

        var name = string.Join(" ", new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrEmpty(s)));
        var roleList = roles.Any() ? string.Join(", ", roles) : "No roles assigned";
        var status = user.IsActive == true ? "Active" : "Inactive";

        var content = $"User: {user.Username}, Name: {name}, Email: {user.Email}, " +
                      $"Status: {status}, Roles: {roleList}";

        var metadata = JsonSerializer.Serialize(new { user.Username, user.Email, Name = name, Roles = roles });

        await EmbedAndUpsertAsync(UserType, userId, content, metadata);
    }

    /// <inheritdoc />
    public async Task SyncRoleAsync(int roleId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var role = await ctx.Set<Role>()
            .FirstOrDefaultAsync(r => r.Id == roleId && r.IsDeleted == false);

        if (role == null)
        {
            await _vectorSearchService.DeleteDocumentAsync(RoleType, roleId);
            return;
        }

        var description = string.IsNullOrEmpty(role.Description) ? "No description" : role.Description;
        var level = role.HierarchyLevel ?? 0;

        var content = $"Role: {role.Name}, Description: {description}, Hierarchy Level: {level}";
        var metadata = JsonSerializer.Serialize(new { role.Name, role.Description, HierarchyLevel = level });

        await EmbedAndUpsertAsync(RoleType, roleId, content, metadata);
    }

    /// <inheritdoc />
    public async Task SyncMenuAsync(int menuId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var menu = await ctx.Set<Menu>()
            .Include(m => m.Category)
            .FirstOrDefaultAsync(m => m.Id == menuId && m.IsDeleted == false);

        if (menu == null)
        {
            await _vectorSearchService.DeleteDocumentAsync(MenuType, menuId);
            return;
        }

        var url = string.IsNullOrEmpty(menu.Url) ? "No URL" : menu.Url;
        var menuType = string.IsNullOrEmpty(menu.MenuType) ? "CHILD" : menu.MenuType;
        var categoryName = menu.Category?.Name ?? "Uncategorized";
        var icon = string.IsNullOrEmpty(menu.Icon) ? "No icon" : menu.Icon;

        var content = $"Menu: {menu.Title}, URL: {url}, Type: {menuType}, " +
                      $"Category: {categoryName}, Icon: {icon}";

        var metadata = JsonSerializer.Serialize(new
        {
            menu.Title,
            menu.Url,
            MenuType = menuType,
            Category = categoryName,
            menu.Icon
        });

        await EmbedAndUpsertAsync(MenuType, menuId, content, metadata);
    }

    /// <inheritdoc />
    public async Task SyncMenuCategoryAsync(int categoryId)
    {
        var ctx = _dbAccessor.GetDbContext();

        var category = await ctx.Set<MenuCategory>()
            .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsDeleted == false);

        if (category == null)
        {
            await _vectorSearchService.DeleteDocumentAsync(MenuCategoryType, categoryId);
            return;
        }

        var description = string.IsNullOrEmpty(category.Description) ? "No description" : category.Description;
        var content = $"Menu Category: {category.Name}, Description: {description}";
        var metadata = JsonSerializer.Serialize(new { category.Name, category.Description });

        await EmbedAndUpsertAsync(MenuCategoryType, categoryId, content, metadata);
    }

    /// <inheritdoc />
    public async Task DeleteEntityVectorAsync(string entityType, int entityId)
    {
        try
        {
            await _vectorSearchService.DeleteDocumentAsync(entityType, entityId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete vector for {EntityType}:{EntityId}", entityType, entityId);
        }
    }

    /// <inheritdoc />
    public async Task RebuildAllVectorsAsync(CancellationToken ct = default)
    {
        var ctx = _dbAccessor.GetDbContext();
        _logger.LogInformation("Starting full vector store rebuild");

        int processed = 0, failed = 0;

        // ── Users ─────────────────────────────────────────────────────────────
        var userIds = await ctx.Set<User>()
            .Where(u => u.IsDeleted == false)
            .Select(u => u.Id)
            .ToListAsync(ct);

        foreach (var id in userIds)
        {
            ct.ThrowIfCancellationRequested();
            try { await SyncUserAsync(id); processed++; }
            catch (Exception ex) { _logger.LogError(ex, "Failed to sync User:{Id}", id); failed++; }
        }

        // ── Roles ─────────────────────────────────────────────────────────────
        var roleIds = await ctx.Set<Role>()
            .Where(r => r.IsDeleted == false)
            .Select(r => r.Id)
            .ToListAsync(ct);

        foreach (var id in roleIds)
        {
            ct.ThrowIfCancellationRequested();
            try { await SyncRoleAsync(id); processed++; }
            catch (Exception ex) { _logger.LogError(ex, "Failed to sync Role:{Id}", id); failed++; }
        }

        // ── Menus ─────────────────────────────────────────────────────────────
        var menuIds = await ctx.Set<Menu>()
            .Where(m => m.IsDeleted == false)
            .Select(m => m.Id)
            .ToListAsync(ct);

        foreach (var id in menuIds)
        {
            ct.ThrowIfCancellationRequested();
            try { await SyncMenuAsync(id); processed++; }
            catch (Exception ex) { _logger.LogError(ex, "Failed to sync Menu:{Id}", id); failed++; }
        }

        // ── MenuCategories ────────────────────────────────────────────────────
        var categoryIds = await ctx.Set<MenuCategory>()
            .Where(c => c.IsDeleted == false)
            .Select(c => c.Id)
            .ToListAsync(ct);

        foreach (var id in categoryIds)
        {
            ct.ThrowIfCancellationRequested();
            try { await SyncMenuCategoryAsync(id); processed++; }
            catch (Exception ex) { _logger.LogError(ex, "Failed to sync MenuCategory:{Id}", id); failed++; }
        }

        _logger.LogInformation(
            "Vector rebuild complete: {Processed} processed, {Failed} failed",
            processed, failed);
    }

    // ─── Private Helper ───────────────────────────────────────────────────────

    private async Task EmbedAndUpsertAsync(string entityType, int entityId, string content, string? metadata)
    {
        try
        {
            var embedding = await _embeddingService.GenerateEmbeddingAsync(content);
            await _vectorSearchService.UpsertDocumentAsync(entityType, entityId, content, embedding, metadata);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to embed and upsert {EntityType}:{EntityId}", entityType, entityId);
            throw;
        }
    }
}
