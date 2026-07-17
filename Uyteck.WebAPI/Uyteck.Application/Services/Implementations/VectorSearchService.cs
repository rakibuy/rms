using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Manages vector document storage and performs cosine similarity search.
///
/// Storage strategy: embeddings are stored as JSON float arrays in a regular
/// text column (embedding_json). This avoids pgvector EF Core type registration
/// complexity and works reliably with any EF Core migration tooling.
///
/// Search strategy: documents are loaded from the database and cosine similarity
/// is computed in-process. For an admin panel with hundreds to low-thousands of
/// documents, this is sub-millisecond and does not require a vector index.
/// A short-lived cache (30 seconds) reduces DB round-trips for repeated queries.
/// </summary>
public class VectorSearchService : IVectorSearchService
{
    private readonly IDbContextAccessor _dbAccessor;
    private readonly IMemoryCache _cache;
    private readonly ILogger<VectorSearchService> _logger;

    // Cache key prefix for loaded vector documents
    private const string CACHE_KEY_ALL   = "vecdocs_all";
    private const string CACHE_KEY_TYPED = "vecdocs_type_";
    private static readonly TimeSpan CACHE_TTL = TimeSpan.FromSeconds(30);

    public VectorSearchService(
        IDbContextAccessor dbAccessor,
        IMemoryCache cache,
        ILogger<VectorSearchService> logger)
    {
        _dbAccessor = dbAccessor;
        _cache      = cache;
        _logger     = logger;
    }

    // ─── Search ───────────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task<List<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        int topK = 5,
        string? entityTypeFilter = null,
        CancellationToken ct = default)
    {
        if (queryEmbedding.Length == 0)
            return [];

        try
        {
            // Load documents (with short-lived cache to reduce DB round-trips)
            var docs = await GetCachedDocumentsAsync(entityTypeFilter, ct);

            if (docs.Count == 0)
            {
                _logger.LogDebug("Vector search: no documents in store yet");
                return [];
            }

            // Compute cosine similarity for all documents in-memory
            var scored = new List<(VectorDocument Doc, double Score)>(docs.Count);

            foreach (var doc in docs)
            {
                if (string.IsNullOrEmpty(doc.EmbeddingJson))
                    continue;

                try
                {
                    var docEmbedding = JsonSerializer.Deserialize<float[]>(doc.EmbeddingJson);
                    if (docEmbedding == null || docEmbedding.Length == 0)
                        continue;

                    var score = CosineSimilarity(queryEmbedding, docEmbedding);
                    scored.Add((doc, score));
                }
                catch (JsonException je)
                {
                    _logger.LogWarning(je, "Failed to deserialize embedding for VectorDocument:{Id}", doc.Id);
                }
            }

            // Return top-K results sorted by descending similarity
            return scored
                .OrderByDescending(x => x.Score)
                .Take(topK)
                .Select(x => new VectorSearchResult(
                    Id:         x.Doc.Id,
                    EntityType: x.Doc.EntityType,
                    EntityId:   x.Doc.EntityId,
                    Content:    x.Doc.Content,
                    Metadata:   x.Doc.Metadata,
                    Score:      Math.Round(x.Score, 4)))
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Vector search failed");
            return [];
        }
    }

    // ─── Upsert ───────────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task UpsertDocumentAsync(
        string entityType,
        int entityId,
        string content,
        float[] embedding,
        string? metadata = null)
    {
        var ctx = _dbAccessor.GetDbContext();
        var contentHash = ComputeHash(content);
        var embeddingJson = JsonSerializer.Serialize(embedding);

        try
        {
            var existing = await ctx.Set<VectorDocument>()
                .FirstOrDefaultAsync(d => d.EntityType == entityType && d.EntityId == entityId);

            if (existing != null)
            {
                // Skip update if content hasn't changed
                if (existing.ContentHash == contentHash)
                {
                    _logger.LogDebug(
                        "Vector doc unchanged for {EntityType}:{EntityId}, skipping re-embed",
                        entityType, entityId);
                    return;
                }

                existing.Content      = content;
                existing.EmbeddingJson = embeddingJson;
                existing.ContentHash  = contentHash;
                existing.Metadata     = metadata;
                existing.UpdatedAt    = DateTime.UtcNow;
            }
            else
            {
                var doc = new VectorDocument
                {
                    EntityType    = entityType,
                    EntityId      = entityId,
                    Content       = content,
                    EmbeddingJson = embeddingJson,
                    ContentHash   = contentHash,
                    Metadata      = metadata,
                    CreatedAt     = DateTime.UtcNow,
                    UpdatedAt     = DateTime.UtcNow
                };
                await ctx.Set<VectorDocument>().AddAsync(doc);
            }

            await ctx.SaveChangesAsync();
            InvalidateCache(entityType);

            _logger.LogDebug("Upserted vector document for {EntityType}:{EntityId}", entityType, entityId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upsert vector document for {EntityType}:{EntityId}", entityType, entityId);
            throw;
        }
    }

    // ─── Delete ───────────────────────────────────────────────────────────────

    /// <inheritdoc />
    public async Task DeleteDocumentAsync(string entityType, int entityId)
    {
        var ctx = _dbAccessor.GetDbContext();

        try
        {
            var doc = await ctx.Set<VectorDocument>()
                .FirstOrDefaultAsync(d => d.EntityType == entityType && d.EntityId == entityId);

            if (doc != null)
            {
                ctx.Set<VectorDocument>().Remove(doc);
                await ctx.SaveChangesAsync();
                InvalidateCache(entityType);
                _logger.LogDebug("Deleted vector document for {EntityType}:{EntityId}", entityType, entityId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete vector document for {EntityType}:{EntityId}", entityType, entityId);
            throw;
        }
    }

    // ─── Private Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Load documents from DB (or cache). Documents without embeddings are excluded.
    /// </summary>
    private async Task<List<VectorDocument>> GetCachedDocumentsAsync(
        string? entityTypeFilter,
        CancellationToken ct)
    {
        var cacheKey = string.IsNullOrEmpty(entityTypeFilter)
            ? CACHE_KEY_ALL
            : CACHE_KEY_TYPED + entityTypeFilter;

        if (_cache.TryGetValue(cacheKey, out List<VectorDocument>? cached) && cached != null)
            return cached;

        var ctx = _dbAccessor.GetDbContext();

        IQueryable<VectorDocument> query = ctx.Set<VectorDocument>()
            .Where(d => d.EmbeddingJson != null);

        if (!string.IsNullOrEmpty(entityTypeFilter))
            query = query.Where(d => d.EntityType == entityTypeFilter);

        var docs = await query
            .AsNoTracking()
            .ToListAsync(ct);

        _cache.Set(cacheKey, docs, CACHE_TTL);
        return docs;
    }

    /// <summary>Remove cached document lists for a given entity type (and the all-docs cache).</summary>
    private void InvalidateCache(string entityType)
    {
        _cache.Remove(CACHE_KEY_ALL);
        _cache.Remove(CACHE_KEY_TYPED + entityType);
    }

    /// <summary>
    /// Compute cosine similarity between two equal-length float vectors.
    /// Returns a value in [-1, 1] where 1 = identical direction.
    /// </summary>
    private static double CosineSimilarity(float[] a, float[] b)
    {
        int len = Math.Min(a.Length, b.Length);
        double dot = 0, normA = 0, normB = 0;

        for (int i = 0; i < len; i++)
        {
            dot   += (double)a[i] * b[i];
            normA += (double)a[i] * a[i];
            normB += (double)b[i] * b[i];
        }

        if (normA == 0 || normB == 0)
            return 0;

        return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }

    /// <summary>SHA256 of content for change detection.</summary>
    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
