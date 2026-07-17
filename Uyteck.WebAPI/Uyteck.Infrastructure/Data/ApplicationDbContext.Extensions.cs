using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Infrastructure.Data;

/// <summary>
/// Partial class extension of ApplicationDbContext.
/// Adds: vector AI entities, pgvector model configuration, and auto-sync hook.
/// </summary>
public partial class ApplicationDbContext
{
    // ─── New DbSets ───────────────────────────────────────────────────────────

    public virtual DbSet<VectorDocument> VectorDocuments { get; set; }
    public virtual DbSet<ChatSession> ChatSessions { get; set; }
    public virtual DbSet<ChatMessage> ChatMessages { get; set; }
    public virtual DbSet<AiQueryLog> AiQueryLogs { get; set; }

    // ─── Service Provider for auto-sync ──────────────────────────────────────

    private IServiceProvider? _serviceProvider;

    /// <summary>
    /// Set the service provider after construction (called from Program.cs startup
    /// or from middleware). Required for the fire-and-forget vector sync in SaveChangesAsync.
    /// </summary>
    public void SetServiceProvider(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    // ─── Model Configuration ──────────────────────────────────────────────────

    /// <summary>
    /// Called by OnModelCreating via the partial method hook.
    /// Configures pgvector extension, vector column type, and relationships.
    /// </summary>
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // ── VectorDocument ────────────────────────────────────────────────────
        modelBuilder.Entity<VectorDocument>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("vector_documents_pkey");

            // EmbeddingJson stores the float[] as a JSON string — no pgvector extension needed
            entity.Property(e => e.EmbeddingJson).HasColumnType("text");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Composite unique index for efficient entity lookup
            entity.HasIndex(e => new { e.EntityType, e.EntityId })
                  .HasDatabaseName("idx_vector_documents_entity")
                  .IsUnique();

            entity.HasIndex(e => e.EntityType)
                  .HasDatabaseName("idx_vector_documents_entity_type");
        });

        // ── ChatSession ───────────────────────────────────────────────────────
        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("chat_sessions_pkey");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LastMessageAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Title).HasDefaultValue("New Chat");

            entity.HasIndex(e => e.UserId).HasDatabaseName("idx_chat_sessions_user_id");
            entity.HasIndex(e => new { e.UserId, e.IsActive })
                  .HasDatabaseName("idx_chat_sessions_user_active");

            entity.HasOne(s => s.User)
                  .WithMany()
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("chat_sessions_user_id_fkey");
        });

        // ── ChatMessage ───────────────────────────────────────────────────────
        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("chat_messages_pkey");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(e => e.SessionId).HasDatabaseName("idx_chat_messages_session_id");
            entity.HasIndex(e => new { e.SessionId, e.CreatedAt })
                  .HasDatabaseName("idx_chat_messages_session_created");

            entity.HasOne(m => m.Session)
                  .WithMany(s => s.Messages)
                  .HasForeignKey(m => m.SessionId)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("chat_messages_session_id_fkey");
        });

        // ── AiQueryLog ────────────────────────────────────────────────────────
        modelBuilder.Entity<AiQueryLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ai_query_logs_pkey");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsSuccess).HasDefaultValue(false);

            entity.HasIndex(e => e.UserId).HasDatabaseName("idx_ai_query_logs_user_id");
            entity.HasIndex(e => e.CreatedAt).HasDatabaseName("idx_ai_query_logs_created_at");
        });
    }

    // ─── Auto-Sync Hook ───────────────────────────────────────────────────────

    /// <summary>
    /// Override SaveChangesAsync to detect User/Role/Menu/MenuCategory changes
    /// and trigger vector sync in a background task (fire and forget).
    /// This never blocks the main save operation.
    /// Vector sync only runs if SetServiceProvider() was called during startup.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Capture entity changes BEFORE saving
        var entityChanges = _serviceProvider != null
            ? DetectVectorSyncCandidates()
            : [];

        var result = await base.SaveChangesAsync(cancellationToken);

        // Fire-and-forget vector sync after successful save
        if (entityChanges.Count > 0 && _serviceProvider != null)
        {
            var capturedProvider = _serviceProvider;

            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = capturedProvider.CreateScope();
                    var syncService = scope.ServiceProvider.GetService<IVectorSyncService>();
                    if (syncService == null) return;

                    foreach (var (entityType, entityId, isDeleted) in entityChanges)
                    {
                        if (isDeleted)
                        {
                            await syncService.DeleteEntityVectorAsync(entityType, entityId);
                        }
                        else
                        {
                            switch (entityType)
                            {
                                case "User":         await syncService.SyncUserAsync(entityId);         break;
                                case "Role":         await syncService.SyncRoleAsync(entityId);         break;
                                case "Menu":         await syncService.SyncMenuAsync(entityId);         break;
                                case "MenuCategory": await syncService.SyncMenuCategoryAsync(entityId); break;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Never crash the application for AI sync failures — just log
                    var logger = capturedProvider
                        .GetService<ILoggerFactory>()
                        ?.CreateLogger("VectorAutoSync");
                    logger?.LogError(ex, "Background vector sync failed after SaveChanges");
                }
            }, CancellationToken.None);
        }

        return result;
    }

    /// <summary>
    /// Detect entities in the change tracker that need vector sync.
    /// Returns deduplicated list of (entityType, entityId, isDeleted) tuples.
    /// </summary>
    private List<(string EntityType, int EntityId, bool IsDeleted)> DetectVectorSyncCandidates()
    {
        var changes = new List<(string, int, bool)>();

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Modified &&
                entry.State != EntityState.Added &&
                entry.State != EntityState.Deleted)
                continue;

            bool isDeleted = entry.State == EntityState.Deleted;

            // Treat soft-deletes (IsDeleted = true on Modified) as deletions
            if (entry.State == EntityState.Modified &&
                entry.CurrentValues.Properties.Any(p => p.Name == "IsDeleted"))
            {
                var isDeletedValue = entry.CurrentValues["IsDeleted"];
                if (isDeletedValue is true)
                    isDeleted = true;
            }

            switch (entry.Entity)
            {
                case Core.Entities.User u:
                    changes.Add(("User", u.Id, isDeleted));
                    break;
                case Core.Entities.Role r:
                    changes.Add(("Role", r.Id, isDeleted));
                    break;
                case Core.Entities.Menu m:
                    changes.Add(("Menu", m.Id, isDeleted));
                    break;
                case Core.Entities.MenuCategory c:
                    changes.Add(("MenuCategory", c.Id, isDeleted));
                    break;
                case Core.Entities.UserRole ur:
                    // UserRole changes affect the user's role list in the vector
                    changes.Add(("User", ur.UserId, false));
                    break;
            }
        }

        // Deduplicate — same entity type+id might appear multiple times
        return changes
            .GroupBy(c => (c.Item1, c.Item2))
            .Select(g => g.First())
            .ToList();
    }
}
