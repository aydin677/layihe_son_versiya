using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.AI;

/// <summary>
/// Groq AI provider implementation.
/// Uses Groq REST API for ultra-fast LLM inference.
/// </summary>
public class GroqProvider : IAIProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GroqProvider> _logger;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly double _temperature;

    public GroqProvider(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GroqProvider> logger)
    {
        _httpClient = httpClientFactory.CreateClient("GroqClient");
        _logger = logger;
        
        // Read API key from configuration (AI:Groq:ApiKey)
        _apiKey = configuration["AI:Groq:ApiKey"]
            ?? throw new InvalidOperationException(
                "Groq API key is not configured. " +
                "Set it in appsettings.Development.json under 'AI:Groq:ApiKey'. " +
                "Get your API key from: https://console.groq.com/keys");
        
        // Validate API key format
        if (_apiKey == "PASTE_YOUR_GROQ_API_KEY_HERE" || 
            _apiKey == "YOUR_ACTUAL_GROQ_API_KEY_HERE" ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            _apiKey.Length < 30)
        {
            throw new InvalidOperationException(
                "Groq API key is not configured properly. " +
                "Please replace the placeholder with your actual API key in appsettings.Development.json. " +
                "Get your API key from: https://console.groq.com/keys");
        }
        
        // Warn if API key doesn't match expected format (Groq keys typically start with "gsk_")
        if (!_apiKey.StartsWith("gsk_"))
        {
            _logger.LogWarning("Groq API key doesn't match expected format (should start with 'gsk_'). Key may be invalid.");
        }
        
        _model = configuration["AI:Groq:Model"] ?? "llama-3.3-70b-versatile";
        _maxTokens = int.Parse(configuration["AI:Groq:MaxTokens"] ?? "2048");
        
        // Parse temperature and clamp to valid range [0.0, 2.0]
        if (double.TryParse(configuration["AI:Groq:Temperature"], out var configuredTemp))
        {
            _temperature = Math.Clamp(configuredTemp, 0.0, 2.0);
        }
        else
        {
            _temperature = 0.7; // Default value
        }
        
        _logger.LogInformation("Groq AI Provider initialized with model: {Model}", _model);
    }

    public async Task<string> GenerateResponseAsync(
        string systemPrompt,
        List<(string role, string content)> conversationHistory,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Build messages array for Groq API (OpenAI-compatible format)
            var messages = new List<object>();

            // Add system prompt
            messages.Add(new
            {
                role = "system",
                content = systemPrompt
            });

            // Add conversation history
            foreach (var (role, content) in conversationHistory)
            {
                messages.Add(new
                {
                    role = role.ToLower(), // "user" or "assistant"
                    content
                });
            }

            // Add current user message
            messages.Add(new
            {
                role = "user",
                content = userMessage
            });

            var requestBody = new
            {
                model = _model,
                messages,
                temperature = _temperature,
                max_tokens = _maxTokens,
                top_p = 0.8,
                stream = false,
                // Disable reasoning output for Qwen 3.6 27B model (non-thinking mode)
                reasoning_effort = "none",
                reasoning_format = "hidden"
            };

            var jsonContent = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                // Preserve Unicode characters (including Azerbaijani: ə, ı, ö, ü, ç, ş, ğ)
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            // Set authorization header
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            var url = "https://api.groq.com/openai/v1/chat/completions";

            _logger.LogInformation("Sending request to Groq API with {MessageCount} messages", messages.Count);

            var response = await _httpClient.PostAsync(url, httpContent, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Groq API error: {StatusCode} - {Error}", response.StatusCode, errorContent);
                
                // Parse error response if possible
                try
                {
                    var errorJson = JsonSerializer.Deserialize<JsonElement>(errorContent);
                    if (errorJson.TryGetProperty("error", out var errorObj))
                    {
                        var errorMessage = errorObj.TryGetProperty("message", out var msgProp) 
                            ? msgProp.GetString() 
                            : errorContent;
                        throw new HttpRequestException($"Groq API error: {errorMessage}");
                    }
                }
                catch (JsonException)
                {
                    // If parsing fails, use raw error content
                }
                
                throw new HttpRequestException($"Groq API returned {response.StatusCode}: {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var groqResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

            // Extract text from response (OpenAI-compatible format)
            if (!groqResponse.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            {
                _logger.LogWarning("Groq API returned no choices");
                throw new InvalidOperationException("Groq API returned no response choices.");
            }

            var firstChoice = choices[0];
            if (!firstChoice.TryGetProperty("message", out var message))
            {
                _logger.LogWarning("Groq API returned no message in choice");
                throw new InvalidOperationException("Groq API returned invalid response structure.");
            }

            if (!message.TryGetProperty("content", out var contentProp))
            {
                _logger.LogWarning("Groq API returned no content in message");
                throw new InvalidOperationException("Groq API returned empty response.");
            }

            var text = contentProp.GetString();

            // DEBUG: Log raw Groq response to identify encoding issues
            _logger.LogInformation("Raw Groq response content (first 200 chars): {Content}", 
                text?.Length > 200 ? text.Substring(0, 200) + "..." : text);

            // Clean up reasoning output from Qwen 3.6 27B model
            // Remove <think>...</think> tags and their content if present
            if (!string.IsNullOrEmpty(text))
            {
                // Remove <think>...</think> blocks (including multiline)
                text = System.Text.RegularExpressions.Regex.Replace(
                    text, 
                    @"<think>.*?</think>", 
                    "", 
                    System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                
                // Trim any extra whitespace
                text = text.Trim();
                
                // If after cleanup the text is empty, return fallback
                if (string.IsNullOrWhiteSpace(text))
                {
                    _logger.LogWarning("Response was empty after removing reasoning tags");
                    text = "I apologize, but I couldn't generate a proper response. Please try again.";
                }
            }

            _logger.LogInformation("Final processed response ({Length} chars): {Content}", 
                text?.Length ?? 0,
                text?.Length > 200 ? text.Substring(0, 200) + "..." : text);

            return text ?? "I apologize, but I couldn't generate a response. Please try again.";
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while calling Groq API");
            throw new InvalidOperationException("Failed to communicate with AI service. Please try again later.", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Groq API response");
            throw new InvalidOperationException("Received invalid response from AI service.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in GroqProvider");
            throw;
        }
    }
}
