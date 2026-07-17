namespace Uyteck.Core.Interfaces;

/// <summary>
/// Generates vector embeddings via the local Ollama nomic-embed-text model.
/// Results are cached in IMemoryCache using SHA256 of the input text as key
/// to avoid redundant API calls during the same cache window.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Generate a 768-dimensional embedding vector for the given text.
    /// Uses IMemoryCache to avoid duplicate Ollama API calls.
    /// </summary>
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default);

    /// <summary>
    /// Generate embeddings for multiple texts in batch.
    /// Each text is individually cached.
    /// </summary>
    Task<List<float[]>> GenerateBatchEmbeddingsAsync(List<string> texts, CancellationToken ct = default);
}
