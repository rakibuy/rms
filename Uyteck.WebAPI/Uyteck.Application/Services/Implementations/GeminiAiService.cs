using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Uyteck.Application.Services.Implementations;

/// <summary>
/// Internal service for calling the Gemini 2.5-flash API.
/// Not registered as a public interface — used internally by KnowledgeAssistantService.
/// </summary>
public class GeminiAiService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GeminiAiService> _logger;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly double _temperature;

    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    public GeminiAiService(
        IHttpClientFactory httpClientFactory,
        ILogger<GeminiAiService> logger,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;

        var kaConfig = configuration.GetSection("KnowledgeAssistant");
        var geminiConfigKey = kaConfig["GeminiConfigKey"] ?? "GoogleAiStudioForWrinth";

        var geminiConfig = configuration.GetSection(geminiConfigKey);
        _apiKey = geminiConfig["ApiKey"] ?? "";
        _model = geminiConfig["Model"] ?? "gemini-2.5-flash";
        _maxTokens = int.TryParse(geminiConfig["MaxTokens"], out var mt) ? mt : 2000;
        _temperature = double.TryParse(geminiConfig["Temperature"], out var temp) ? temp : 0.7;
    }

    /// <summary>
    /// Call Gemini API with system instruction, conversation history, and current message.
    /// Returns (responseText, tokensUsed).
    /// </summary>
    public async Task<(string Response, int TokensUsed)> GenerateAsync(
        string systemInstruction,
        List<GeminiMessage> history,
        CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_apiKey) || _apiKey == "YOUR_GOOGLE_AI_KEY")
        {
            _logger.LogWarning("Gemini API key not configured — returning placeholder response");
            return ("AI service is not configured. Please set the GoogleAiStudioForWrinth:ApiKey in appsettings.", 0);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("GoogleAiStudioWritingClient");
            var url = $"{BaseUrl}/{_model}:generateContent?key={_apiKey}";

            var requestBody = new GeminiRequest
            {
                SystemInstruction = new GeminiContent
                {
                    Parts = [new GeminiPart { Text = systemInstruction }]
                },
                Contents = history,
                GenerationConfig = new GeminiGenerationConfig
                {
                    MaxOutputTokens = _maxTokens,
                    Temperature = _temperature
                }
            };

            var json = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync(url, content, ct);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogError("Gemini API error {Status}: {Body}", response.StatusCode, errorBody);
                return ($"AI service returned an error ({response.StatusCode}). Please try again.", 0);
            }

            var responseJson = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(responseJson);

            var root = doc.RootElement;
            var candidateText = root
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString() ?? "";

            var tokensUsed = 0;
            if (root.TryGetProperty("usageMetadata", out var usage))
            {
                if (usage.TryGetProperty("totalTokenCount", out var tokenProp))
                    tokensUsed = tokenProp.GetInt32();
            }

            return (candidateText, tokensUsed);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Gemini API call timed out");
            return ("Request timed out. Please try a shorter question.", 0);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini API call failed");
            return ("An error occurred while contacting the AI service. Please try again.", 0);
        }
    }
}

// ─── Gemini API Request/Response Models ──────────────────────────────────────

public class GeminiRequest
{
    [JsonPropertyName("system_instruction")]
    public GeminiContent? SystemInstruction { get; set; }

    [JsonPropertyName("contents")]
    public List<GeminiMessage> Contents { get; set; } = [];

    [JsonPropertyName("generationConfig")]
    public GeminiGenerationConfig? GenerationConfig { get; set; }
}

public class GeminiContent
{
    [JsonPropertyName("parts")]
    public List<GeminiPart> Parts { get; set; } = [];
}

public class GeminiMessage
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = "user"; // "user" or "model"

    [JsonPropertyName("parts")]
    public List<GeminiPart> Parts { get; set; } = [];
}

public class GeminiPart
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";
}

public class GeminiGenerationConfig
{
    [JsonPropertyName("maxOutputTokens")]
    public int MaxOutputTokens { get; set; } = 2000;

    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.7;
}
