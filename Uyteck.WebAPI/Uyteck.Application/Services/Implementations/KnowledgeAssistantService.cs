using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.KnowledgeAssistant;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Full RAG (Retrieval-Augmented Generation) pipeline for the Knowledge Assistant.
/// Flow: Embed query → Vector search → Build context → Call Gemini → Persist → Return.
/// All steps are timed for performance logging.
/// </summary>
public class KnowledgeAssistantService : IKnowledgeAssistantService
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IVectorSearchService _vectorSearchService;
    private readonly IChatSessionService _sessionService;
    private readonly GeminiAiService _geminiService;
    private readonly IDbContextAccessor _dbAccessor;
    private readonly ILogger<KnowledgeAssistantService> _logger;
    private readonly int _topK;
    private readonly int _maxHistoryMessages;

    // System prompt supports both Bangla and English
    private const string SystemPrompt = """
        You are a helpful AI assistant for the Uyteck Admin System.
        Answer questions based ONLY on the provided context information about users, roles, menus, and system configuration.
        If the context doesn't contain enough information to answer the question, say so honestly — do not make up information.
        Support both Bangla (বাংলা) and English — respond in the same language as the user's question.
        Be accurate, concise, and helpful.

        When listing items, use markdown formatting (bullet points, bold text) for readability.
        For technical topics, be precise. For general questions, be conversational.

        At the end of your response, suggest 2-3 relevant follow-up questions the user might want to ask, formatted as:
        SUGGESTED_QUESTIONS:
        - Question 1
        - Question 2
        - Question 3
        """;

    public KnowledgeAssistantService(
        IEmbeddingService embeddingService,
        IVectorSearchService vectorSearchService,
        IChatSessionService sessionService,
        GeminiAiService geminiService,
        IDbContextAccessor dbAccessor,
        ILogger<KnowledgeAssistantService> logger,
        IConfiguration configuration)
    {
        _embeddingService = embeddingService;
        _vectorSearchService = vectorSearchService;
        _sessionService = sessionService;
        _geminiService = geminiService;
        _dbAccessor = dbAccessor;
        _logger = logger;

        var config = configuration.GetSection("KnowledgeAssistant");
        _topK = int.TryParse(config["TopKResults"], out var k) ? k : 5;
        _maxHistoryMessages = int.TryParse(config["MaxChatHistoryMessages"], out var h) ? h : 20;
    }

    /// <inheritdoc />
    public async Task<ChatResponseDto> ChatAsync(
        int userId,
        int? sessionId,
        string userMessage,
        CancellationToken ct = default)
    {
        var totalSw = Stopwatch.StartNew();
        var ctx = _dbAccessor.GetDbContext();

        // Step 1: Get or create session
        var session = await _sessionService.GetOrCreateSessionAsync(userId, sessionId);
        bool isFirstMessage = !await ctx.Set<ChatMessage>()
            .AnyAsync(m => m.SessionId == session.Id, ct);

        // Step 2: Generate embedding for user query
        var embeddingSw = Stopwatch.StartNew();
        var queryEmbedding = await _embeddingService.GenerateEmbeddingAsync(userMessage, ct);
        embeddingSw.Stop();

        // Step 3: Vector search for relevant context
        var searchSw = Stopwatch.StartNew();
        var searchResults = await _vectorSearchService.SearchAsync(queryEmbedding, _topK, ct: ct);
        searchSw.Stop();

        // Step 4: Build context string from search results
        var contextBuilder = new StringBuilder();
        var contextDocIds = new List<int>();

        if (searchResults.Count > 0)
        {
            contextBuilder.AppendLine("=== CONTEXT FROM KNOWLEDGE BASE ===");
            foreach (var result in searchResults.OrderByDescending(r => r.Score))
            {
                contextBuilder.AppendLine($"[{result.EntityType}] {result.Content} (relevance: {result.Score:P0})");
                contextDocIds.Add(result.Id);
            }
            contextBuilder.AppendLine("=== END CONTEXT ===");
        }
        else
        {
            contextBuilder.AppendLine("No relevant information found in the knowledge base for this query.");
        }

        // Step 5: Get recent chat history
        var recentMessages = await ctx.Set<ChatMessage>()
            .Where(m => m.SessionId == session.Id)
            .OrderByDescending(m => m.CreatedAt)
            .Take(_maxHistoryMessages)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

        // Step 6: Build Gemini message history
        var geminiHistory = new List<GeminiMessage>();

        // Add context as first user message if there are no previous messages yet
        // Otherwise prepend context to the current message
        var contextText = contextBuilder.ToString();

        // Add previous conversation history
        foreach (var msg in recentMessages)
        {
            geminiHistory.Add(new GeminiMessage
            {
                Role = msg.Role == "user" ? "user" : "model",
                Parts = [new GeminiPart { Text = msg.Content }]
            });
        }

        // Add current message with context prepended
        var currentMessageWithContext = string.IsNullOrEmpty(contextText)
            ? userMessage
            : $"{contextText}\n\nUser Question: {userMessage}";

        geminiHistory.Add(new GeminiMessage
        {
            Role = "user",
            Parts = [new GeminiPart { Text = currentMessageWithContext }]
        });

        // Step 7: Call Gemini API
        var aiSw = Stopwatch.StartNew();
        var (aiResponse, tokensUsed) = await _geminiService.GenerateAsync(SystemPrompt, geminiHistory, ct);
        aiSw.Stop();

        // Step 8: Parse suggested questions from AI response
        var (cleanResponse, suggestedQuestions) = ParseAiResponse(aiResponse);

        totalSw.Stop();

        // Step 9: Save user message
        var userMsg = new ChatMessage
        {
            SessionId = session.Id,
            Role = "user",
            Content = userMessage,
            CreatedAt = DateTime.UtcNow
        };
        await ctx.Set<ChatMessage>().AddAsync(userMsg, ct);

        // Step 10: Save assistant response
        var assistantMsg = new ChatMessage
        {
            SessionId = session.Id,
            Role = "assistant",
            Content = cleanResponse,
            ContextDocIds = contextDocIds.Count > 0 ? JsonSerializer.Serialize(contextDocIds) : null,
            TokensUsed = tokensUsed,
            ResponseTimeMs = (int)totalSw.ElapsedMilliseconds,
            CreatedAt = DateTime.UtcNow
        };
        await ctx.Set<ChatMessage>().AddAsync(assistantMsg, ct);

        // Step 11: Update session metadata
        session.LastMessageAt = DateTime.UtcNow;

        // Generate title for first message
        if (isFirstMessage && session.Title == "New Chat")
        {
            session.Title = await GenerateSessionTitleAsync(userMessage);
        }

        // Step 12: Log the query
        var queryLog = new AiQueryLog
        {
            UserId = userId,
            SessionId = session.Id,
            Query = userMessage,
            Response = cleanResponse.Length > 2000 ? cleanResponse[..2000] : cleanResponse,
            EmbeddingTimeMs = (int)embeddingSw.ElapsedMilliseconds,
            SearchTimeMs = (int)searchSw.ElapsedMilliseconds,
            AiResponseTimeMs = (int)aiSw.ElapsedMilliseconds,
            TotalTimeMs = (int)totalSw.ElapsedMilliseconds,
            TokensUsed = tokensUsed,
            IsSuccess = true,
            CreatedAt = DateTime.UtcNow
        };
        await ctx.Set<AiQueryLog>().AddAsync(queryLog, ct);

        await ctx.SaveChangesAsync(ct);

        _logger.LogInformation(
            "AI chat complete for user {UserId}: embed={EmbedMs}ms, search={SearchMs}ms, ai={AiMs}ms, total={TotalMs}ms, tokens={Tokens}",
            userId,
            embeddingSw.ElapsedMilliseconds,
            searchSw.ElapsedMilliseconds,
            aiSw.ElapsedMilliseconds,
            totalSw.ElapsedMilliseconds,
            tokensUsed);

        return new ChatResponseDto(
            session.Id,
            session.Title,
            cleanResponse,
            suggestedQuestions,
            tokensUsed,
            (int)totalSw.ElapsedMilliseconds);
    }

    /// <inheritdoc />
    public async Task<string> GenerateSessionTitleAsync(string firstMessage)
    {
        try
        {
            // Use Gemini to generate a short title (max 8 words)
            var titlePrompt = $"Generate a very short title (maximum 8 words, no quotes) for a chat that starts with: \"{firstMessage.Trim()}\"";

            var messages = new List<GeminiMessage>
            {
                new() { Role = "user", Parts = [new GeminiPart { Text = titlePrompt }] }
            };

            var (title, _) = await _geminiService.GenerateAsync(
                "You generate short, descriptive titles for chat conversations. Output only the title, no quotes or extra text.",
                messages);

            // Clean up and truncate
            title = title.Trim().TrimStart('"', '\'').TrimEnd('"', '\'');
            if (title.Length > 200) title = title[..200];
            if (string.IsNullOrWhiteSpace(title)) title = firstMessage.Length > 50 ? firstMessage[..50] + "..." : firstMessage;

            return title;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate session title, using truncated message");
            return firstMessage.Length > 50 ? firstMessage[..50] + "..." : firstMessage;
        }
    }

    // ─── Private Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Split AI response into the main text and suggested follow-up questions.
    /// </summary>
    private static (string CleanResponse, List<string> SuggestedQuestions) ParseAiResponse(string rawResponse)
    {
        var questions = new List<string>();
        const string marker = "SUGGESTED_QUESTIONS:";

        var markerIndex = rawResponse.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (markerIndex < 0)
            return (rawResponse.Trim(), questions);

        var mainText = rawResponse[..markerIndex].Trim();
        var questionsBlock = rawResponse[(markerIndex + marker.Length)..].Trim();

        foreach (var line in questionsBlock.Split('\n'))
        {
            var trimmed = line.Trim().TrimStart('-', '*', '•', ' ');
            if (!string.IsNullOrWhiteSpace(trimmed))
                questions.Add(trimmed);
        }

        return (mainText, questions.Take(3).ToList());
    }
}
