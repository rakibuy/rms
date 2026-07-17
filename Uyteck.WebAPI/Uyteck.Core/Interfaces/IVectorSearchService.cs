namespace Uyteck.Core.Interfaces;

/// <summary>
/// Manages vector document storage and semantic similarity search using pgvector.
/// </summary>
public interface IVectorSearchService
{
    /// <summary>
    /// Find the top-K most semantically similar documents using cosine similarity.
    /// </summary>
    /// <param name="queryEmbedding">Query vector (768 dims)</param>
    /// <param name="topK">Number of results to return</param>
    /// <param name="entityTypeFilter">Optional: restrict to "User", "Role", "Menu", or "MenuCategory"</param>
    Task<List<VectorSearchResult>> SearchAsync(
        float[] queryEmbedding,
        int topK = 5,
        string? entityTypeFilter = null,
        CancellationToken ct = default);

    /// <summary>
    /// Insert or update a vector document. Uses ContentHash to skip unchanged content.
    /// </summary>
    Task UpsertDocumentAsync(
        string entityType,
        int entityId,
        string content,
        float[] embedding,
        string? metadata = null);

    /// <summary>
    /// Remove all vector documents for a given entity (used when entity is deleted).
    /// </summary>
    Task DeleteDocumentAsync(string entityType, int entityId);
}

/// <summary>
/// Result from a pgvector cosine similarity search.
/// </summary>
/// <param name="Id">VectorDocument primary key</param>
/// <param name="EntityType">Source entity type ("User", "Role", etc.)</param>
/// <param name="EntityId">Source entity primary key</param>
/// <param name="Content">The text content that was embedded</param>
/// <param name="Metadata">Optional JSON metadata string</param>
/// <param name="Score">Cosine similarity score (0-1, higher = more similar)</param>
public record VectorSearchResult(
    int Id,
    string EntityType,
    int EntityId,
    string Content,
    string? Metadata,
    double Score);
