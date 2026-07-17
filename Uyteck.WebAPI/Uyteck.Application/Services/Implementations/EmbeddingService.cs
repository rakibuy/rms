using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartComponents.LocalEmbeddings;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Generates text embeddings using a local ONNX model (bge-micro-v2, 384 dims).
/// The model is downloaded automatically on first run (~21 MB) and cached locally.
/// No external service (Ollama, API) required — runs entirely in-process.
///
/// Results are cached in IMemoryCache using a SHA256 key to avoid re-embedding
/// identical texts within the same process lifetime.
/// </summary>
public class EmbeddingService : IEmbeddingService, IDisposable
{
    private readonly LocalEmbedder _embedder;
    private readonly IMemoryCache   _cache;
    private readonly ILogger<EmbeddingService> _logger;
    private readonly TimeSpan _cacheTtl;

    public EmbeddingService(
        IMemoryCache cache,
        ILogger<EmbeddingService> logger,
        IConfiguration configuration)
    {
        _cache  = cache;
        _logger = logger;

        var minutes = int.TryParse(
            configuration["KnowledgeAssistant:CacheEmbeddingMinutes"], out var m) ? m : 60;
        _cacheTtl = TimeSpan.FromMinutes(minutes);

        // LocalEmbedder downloads bge-micro-v2 (~21 MB) on first use and stores it in
        // %LOCALAPPDATA%\Microsoft\SmartComponents\LocalEmbeddings
        _embedder = new LocalEmbedder();

        _logger.LogInformation(
            "LocalEmbedder initialized (model: bge-micro-v2, dims: 384, cache TTL: {Ttl})",
            _cacheTtl);
    }

    /// <inheritdoc />
    public Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.FromResult(Array.Empty<float>());

        var cacheKey = "emb_" + ComputeHash(text);

        if (_cache.TryGetValue(cacheKey, out float[]? cached) && cached != null)
        {
            _logger.LogDebug("Embedding cache hit for text length {Len}", text.Length);
            return Task.FromResult(cached);
        }

        // Synchronous ONNX inference — no I/O, sub-millisecond for typical texts
        var embedding = _embedder.Embed(text);
        var floats    = embedding.Values.ToArray();

        _cache.Set(cacheKey, floats, _cacheTtl);

        _logger.LogDebug(
            "Generated embedding: dims={Dims}, text_len={Len}",
            floats.Length, text.Length);

        return Task.FromResult(floats);
    }

    /// <inheritdoc />
    public async Task<List<float[]>> GenerateBatchEmbeddingsAsync(
        List<string> texts,
        CancellationToken ct = default)
    {
        var results = new List<float[]>(texts.Count);

        foreach (var text in texts)
        {
            ct.ThrowIfCancellationRequested();
            results.Add(await GenerateEmbeddingAsync(text, ct));
        }

        return results;
    }

    public void Dispose()
    {
        _embedder.Dispose();
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
