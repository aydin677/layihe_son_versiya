using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.AI;

/// <summary>
/// Google Gemini AI provider implementation.
/// Uses Gemini REST API (v1beta) for text generation.
/// Supports AZ/EN/RU multilingual responses with proper Unicode handling.
/// </summary>
public class GeminiProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeminiProvider> _logger;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly double _temperature;

    // JSON serializer options: preserve Unicode chars (ə, ı, ö, ü, ş, ç, ğ etc.)
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public GeminiProvider(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GeminiProvider> logger)
    {
        _httpClient = httpClientFactory.CreateClient("GeminiClient");
        _logger = logger;

        _apiKey = configuration["AI:Gemini:ApiKey"]
            ?? throw new InvalidOperationException(
                "Gemini API key is not configured. " +
                "Set AI:Gemini:ApiKey in appsettings.Development.json. " +
                "Get your key from: https://aistudio.google.com/app/apikey");

        if (_apiKey is "YOUR_GEMINI_API_KEY" or "PASTE_YOUR_GEMINI_API_KEY_HERE"
            || string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new InvalidOperationException(
                "Gemini API key is a placeholder. " +
                "Replace YOUR_GEMINI_API_KEY with your actual key in appsettings.Development.json.");
        }

        if (_apiKey.Length < 10)
        {
            throw new InvalidOperationException(
                "Gemini API key appears too short. Check your appsettings.Development.json.");
        }

        _model = configuration["AI:Gemini:Model"] ?? "gemini-3.6-flash";
        _maxTokens = int.TryParse(configuration["AI:Gemini:MaxTokens"], out var mt) ? mt : 1024;

        if (double.TryParse(configuration["AI:Gemini:Temperature"],
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var temp))
        {
            _temperature = Math.Clamp(temp, 0.0, 2.0);
        }
        else
        {
            _temperature = 0.7;
        }

        _logger.LogInformation("Gemini AI Provider initialized. Model: {Model}, MaxTokens: {MaxTokens}",
            _model, _maxTokens);
    }

    public async Task<string> GenerateResponseAsync(
        string systemPrompt,
        List<(string role, string content)> conversationHistory,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Build conversation contents (user / model turns)
            var contents = new List<object>();

            foreach (var (role, content) in conversationHistory)
            {
                // Gemini uses "user" and "model" (not "assistant")
                var geminiRole = role.ToLowerInvariant() == "assistant" ? "model" : "user";
                contents.Add(new
                {
                    role = geminiRole,
                    parts = new[] { new { text = content } }
                });
            }

            // Add current user message
            contents.Add(new
            {
                role = "user",
                parts = new[] { new { text = userMessage } }
            });

            // Use Gemini's native systemInstruction field — cleanest way to inject system prompt
            // This keeps it separate from conversation turns
            var requestBody = new
            {
                systemInstruction = new
                {
                    parts = new[] { new { text = systemPrompt } }
                },
                contents,
                generationConfig = new
                {
                    temperature = _temperature,
                    maxOutputTokens = _maxTokens,
                    topP = 0.95
                    // topK is NOT included: deprecated in Gemini 2.x, causes 400 errors
                }
            };

            var json = JsonSerializer.Serialize(requestBody, _jsonOptions);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            // Gemini REST endpoint: model name in path, API key as query param
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            _logger.LogInformation(
                "Sending request to Gemini API. Model: {Model}, Turns: {Count}",
                _model, contents.Count);

            var response = await _httpClient.PostAsync(url, httpContent, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Gemini API error: {StatusCode} — {Error}", response.StatusCode, errorBody);
                throw new HttpRequestException(
                    $"Gemini API returned {(int)response.StatusCode} {response.StatusCode}: {errorBody}");
            }

            // Read response as UTF-8 string — preserves ə, ı, ö, ü, ş, ç, ğ
            var responseBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var responseBody = Encoding.UTF8.GetString(responseBytes);

            _logger.LogDebug("Raw Gemini response (first 300 chars): {Body}",
                responseBody.Length > 300 ? responseBody[..300] + "..." : responseBody);

            var parsed = JsonSerializer.Deserialize<JsonElement>(responseBody);

            // Extract text: candidates[0].content.parts[0].text
            if (!parsed.TryGetProperty("candidates", out var candidates)
                || candidates.GetArrayLength() == 0)
            {
                _logger.LogWarning("Gemini API returned no candidates. Full response: {Body}", responseBody);

                // Check for prompt feedback (e.g. safety block)
                if (parsed.TryGetProperty("promptFeedback", out var feedback))
                    _logger.LogWarning("Gemini promptFeedback: {Feedback}", feedback.ToString());

                throw new InvalidOperationException("Gemini API returned no candidates.");
            }

            var firstCandidate = candidates[0];

            // Check finish reason
            if (firstCandidate.TryGetProperty("finishReason", out var finishReason))
            {
                var reason = finishReason.GetString();
                if (reason is "SAFETY" or "RECITATION" or "OTHER")
                {
                    _logger.LogWarning("Gemini response blocked. Finish reason: {Reason}", reason);
                    throw new InvalidOperationException($"Gemini response was blocked: {reason}");
                }
            }

            if (!firstCandidate.TryGetProperty("content", out var contentNode)
                || !contentNode.TryGetProperty("parts", out var parts)
                || parts.GetArrayLength() == 0)
            {
                throw new InvalidOperationException("Gemini API returned empty content.");
            }

            var text = parts[0].GetProperty("text").GetString();

            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("Gemini returned empty text");
                return string.Empty;
            }

            // Strip any stray <think>...</think> blocks (defensive, Gemini shouldn't produce these)
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                @"<think>.*?</think>",
                string.Empty,
                System.Text.RegularExpressions.RegexOptions.Singleline |
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            text = text.Trim();

            _logger.LogInformation(
                "Gemini response received ({Length} chars): {Preview}",
                text.Length,
                text.Length > 150 ? text[..150] + "..." : text);

            return text;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error calling Gemini API");
            throw new InvalidOperationException(
                "Failed to communicate with AI service. Please try again later.", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini API response");
            throw new InvalidOperationException(
                "Received invalid response from AI service.", ex);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            _logger.LogError(ex, "Unexpected error in GeminiProvider");
            throw;
        }
    }
}
