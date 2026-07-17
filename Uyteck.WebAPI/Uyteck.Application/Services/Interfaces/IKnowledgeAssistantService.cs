using Uyteck.Application.DTOs.KnowledgeAssistant;

namespace Uyteck.Application.Services.Interfaces;

/// <summary>
/// Orchestrates the full RAG (Retrieval-Augmented Generation) pipeline:
/// 1. Embed the user query via Ollama
/// 2. Search vector DB for relevant context documents
/// 3. Build a prompt with system instructions + context + chat history
/// 4. Call Gemini 2.5-flash for a response
/// 5. Persist the conversation and log the query
/// </summary>
public interface IKnowledgeAssistantService
{
    /// <summary>
    /// Process a user chat message and return an AI-generated response.
    /// Creates a new session if sessionId is null.
    /// </summary>
    Task<ChatResponseDto> ChatAsync(
        int userId,
        int? sessionId,
        string userMessage,
        CancellationToken ct = default);

    /// <summary>
    /// Generate a short descriptive title for a chat session from the first user message.
    /// </summary>
    Task<string> GenerateSessionTitleAsync(string firstMessage);
}
