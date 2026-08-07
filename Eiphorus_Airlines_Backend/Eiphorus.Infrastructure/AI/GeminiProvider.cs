using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.AI;

/// <summary>
/// Google Gemini AI provider implementation.
/// Uses Gemini REST API for text generation.
/// </summary>
public class GeminiProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeminiProvider> _logger;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly double _temperature;

    public GeminiProvider(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GeminiProvider> logger)
    {
        _httpClient = httpClientFactory.CreateClient("GeminiClient");
        _logger = logger;
        
        // Try to get API key from multiple sources (in order of precedence):
        // 1. Environment variable
        // 2. Configuration (appsettings.Development.json, appsettings.json, etc.)
        _apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
            ?? configuration["AI:Gemini:ApiKey"]
            ?? throw new InvalidOperationException(
                "Gemini API key is not configured. " +
                "Set it in appsettings.Development.json (AI:Gemini:ApiKey) or as environment variable (GEMINI_API_KEY).");
        
        // Validate API key format
        if (_apiKey == "PASTE_YOUR_GEMINI_API_KEY_HERE" || 
            _apiKey == "YOUR_ACTUAL_GEMINI_API_KEY_HERE" ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            _apiKey.Length < 30)
        {
            throw new InvalidOperationException(
                "Gemini API key is not configured properly. " +
                "Please replace the placeholder with your actual API key in appsettings.Development.json. " +
                "Get your API key from: https://makersuite.google.com/app/apikey");
        }
        
        // Warn if API key doesn't match expected format (most Gemini keys start with "AIzaSy")
        if (!_apiKey.StartsWith("AIzaSy"))
        {
            _logger.LogWarning("Gemini API key doesn't match expected format (should start with 'AIzaSy'). Key may be invalid.");
        }
        
        _model = configuration["AI:Gemini:Model"] ?? "gemini-1.5-pro-latest";
        _maxTokens = int.Parse(configuration["AI:Gemini:MaxTokens"] ?? "2048");
        
        // Parse temperature and clamp to valid range [0.0, 2.0]
        if (double.TryParse(configuration["AI:Gemini:Temperature"], out var configuredTemp))
        {
            _temperature = Math.Clamp(configuredTemp, 0.0, 2.0);
        }
        else
        {
            _temperature = 0.7; // Default value
        }
        
        _logger.LogInformation("Gemini AI Provider initialized with model: {Model}", _model);
    }

    public async Task<string> GenerateResponseAsync(
        string systemPrompt,
        List<(string role, string content)> conversationHistory,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Build contents array for Gemini API
            var contents = new List<object>();

            // Add system prompt as first user message (Gemini doesn't have a dedicated system role)
            contents.Add(new
            {
                role = "user",
                parts = new[] { new { text = $"System Instructions:\n{systemPrompt}\n\nPlease follow these instructions strictly for all responses." } }
            });

            contents.Add(new
            {
                role = "model",
                parts = new[] { new { text = "Understood. I will follow all system instructions strictly and act as a professional Eiphorus Airlines customer support assistant." } }
            });

            // Add conversation history
            foreach (var (role, content) in conversationHistory)
            {
                // Map roles: "user" stays "user", "assistant" becomes "model"
                var geminiRole = role.ToLower() == "assistant" ? "model" : "user";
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

            var requestBody = new
            {
                contents,
                generationConfig = new
                {
                    temperature = _temperature,
                    maxOutputTokens = _maxTokens,
                    topP = 0.95,
                    topK = 40
                },
                safetySettings = new[]
                {
                    new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_NONE" },
                    new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_NONE" },
                    new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_NONE" },
                    new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_NONE" }
                }
            };

            var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            _logger.LogInformation("Sending request to Gemini API with {MessageCount} messages", contents.Count);

            var response = await _httpClient.PostAsync(url, httpContent, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Gemini API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                throw new HttpRequestException($"Gemini API returned {response.StatusCode}: {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var geminiResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

            // Extract text from response
            var candidates = geminiResponse.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
            {
                _logger.LogWarning("Gemini API returned no candidates");
                throw new InvalidOperationException("Gemini API returned no response candidates.");
            }

            var firstCandidate = candidates[0];
            var responseContent_Data = firstCandidate.GetProperty("content");
            var parts = responseContent_Data.GetProperty("parts");
            
            if (parts.GetArrayLength() == 0)
            {
                _logger.LogWarning("Gemini API returned no parts in response");
                throw new InvalidOperationException("Gemini API returned empty response.");
            }

            var text = parts[0].GetProperty("text").GetString();

            _logger.LogInformation("Received response from Gemini API ({Length} chars)", text?.Length ?? 0);

            return text ?? "I apologize, but I couldn't generate a response. Please try again.";
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while calling Gemini API");
            throw new InvalidOperationException("Failed to communicate with AI service. Please try again later.", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Gemini API response");
            throw new InvalidOperationException("Received invalid response from AI service.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in GeminiProvider");
            throw;
        }
    }
}
