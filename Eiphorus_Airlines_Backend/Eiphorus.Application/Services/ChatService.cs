using Eiphorus.Application.DTOs.Chat;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// AI-powered chatbot service for Eiphorus Airlines.
/// Uses Google Gemini API (or other providers via IAIProvider).
/// Provides context-aware, multilingual customer support with strict security rules.
/// </summary>
public class ChatService : IChatService
{
    private readonly IChatRepository _chatRepository;
    private readonly IAIProvider _aiProvider;
    private readonly IKnowledgeContextBuilder _knowledgeContextBuilder;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        IChatRepository chatRepository,
        IAIProvider aiProvider,
        IKnowledgeContextBuilder knowledgeContextBuilder,
        ILogger<ChatService> logger)
    {
        _chatRepository = chatRepository;
        _aiProvider = aiProvider;
        _knowledgeContextBuilder = knowledgeContextBuilder;
        _logger = logger;
    }

    public async Task<ChatResponse> SendMessageAsync(
        ChatRequest request,
        string? userId,
        CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                throw new ArgumentException("Message cannot be empty.");

            var sessionId = request.SessionId ?? Guid.NewGuid().ToString();

            // Get or create conversation
            ChatConversation conversation;
            if (request.ConversationId.HasValue)
            {
                conversation = await _chatRepository.GetConversationAsync(request.ConversationId.Value, ct)
                    ?? await _chatRepository.CreateConversationAsync(userId, sessionId, ct);
            }
            else
            {
                conversation = await _chatRepository.CreateConversationAsync(userId, sessionId, ct);
            }

            // Detect language
            var detectedLanguage = DetectLanguage(request.Message, request.PreferredLanguage);

            // Save user message
            await _chatRepository.AddMessageAsync(new ChatMessage
            {
                ConversationId = conversation.Id,
                Role = MessageRole.User,
                Content = request.Message.Trim(),
                DetectedLanguage = detectedLanguage,
                SentAt = DateTime.UtcNow
            }, ct);

            // Build knowledge context from database
            _logger.LogInformation("Building knowledge context for user {UserId}", userId ?? "anonymous");
            var knowledgeContext = await _knowledgeContextBuilder.BuildKnowledgeContextAsync(userId, ct);

            // Build system prompt
            var systemPrompt = BuildSystemPrompt(knowledgeContext, detectedLanguage);

            // Get recent conversation history (last 10 messages)
            var recentMessages = await _chatRepository.GetRecentMessagesAsync(conversation.Id, 10, ct);
            
            // Build conversation history for AI (excluding the just-added user message)
            var conversationHistory = recentMessages
                .Where(m => m.Id != 0) // Exclude unsaved messages
                .OrderBy(m => m.SentAt)
                .Take(recentMessages.Count() - 1) // Exclude last message (current user message)
                .Select(m => (
                    role: m.Role == MessageRole.User ? "user" : "assistant",
                    content: m.Content
                ))
                .ToList();

            _logger.LogInformation("Generating AI response for conversation {ConversationId} with {HistoryCount} history messages",
                conversation.Id, conversationHistory.Count);

            // Generate AI response
            var aiReply = await _aiProvider.GenerateResponseAsync(
                systemPrompt,
                conversationHistory,
                request.Message,
                ct);

            if (string.IsNullOrWhiteSpace(aiReply))
            {
                aiReply = detectedLanguage switch
                {
                    "az" => "Üzr istəyirəm, cavab yarada bilmədim. Zəhmət olmasa yenidən cəhd edin.",
                    "ru" => "Извините, я не смог сгенерировать ответ. Пожалуйста, попробуйте снова.",
                    _ => "I apologize, but I couldn't generate a response. Please try again."
                };
            }

            // Save assistant message
            await _chatRepository.AddMessageAsync(new ChatMessage
            {
                ConversationId = conversation.Id,
                Role = MessageRole.Assistant,
                Content = aiReply,
                DetectedLanguage = detectedLanguage,
                SentAt = DateTime.UtcNow
            }, ct);

            // Get updated history
            var history = await _chatRepository.GetRecentMessagesAsync(conversation.Id, 20, ct);

            _logger.LogInformation("Successfully generated AI response for conversation {ConversationId}", conversation.Id);

            return new ChatResponse
            {
                ConversationId = conversation.Id,
                Reply = aiReply,
                Language = detectedLanguage,
                History = history.Select(m => new ChatMessageDto
                {
                    Id = m.Id,
                    Role = m.Role.ToString(),
                    Content = m.Content,
                    Language = m.DetectedLanguage,
                    SentAt = m.SentAt
                }).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating chatbot response");
            
            var detectedLang = DetectLanguage(request.Message, request.PreferredLanguage);
            var errorMessage = detectedLang switch
            {
                "az" => "Üzr istəyirəm, xəta baş verdi. Zəhmət olmasa bir az sonra yenidən cəhd edin.",
                "ru" => "Извините, произошла ошибка. Пожалуйста, попробуйте позже.",
                _ => "I apologize, but an error occurred. Please try again later."
            };

            throw new InvalidOperationException(errorMessage, ex);
        }
    }

    public async Task<IEnumerable<ChatMessageDto>> GetHistoryAsync(
        int conversationId,
        CancellationToken ct = default)
    {
        var messages = await _chatRepository.GetRecentMessagesAsync(conversationId, 50, ct);
        return messages.Select(m => new ChatMessageDto
        {
            Id = m.Id,
            Role = m.Role.ToString(),
            Content = m.Content,
            Language = m.DetectedLanguage,
            SentAt = m.SentAt
        });
    }

    /// <summary>
    /// Detects the language of the user's message.
    /// Supports Azerbaijani, English, and Russian.
    /// </summary>
    private static string DetectLanguage(string text, string? preferredLanguage)
    {
        // Check for Cyrillic characters (Russian)
        if (text.Any(c => c >= '\u0400' && c <= '\u04FF'))
            return "ru";

        // Check for Azerbaijani-specific characters
        if (text.Contains('ə') || text.Contains('ğ') || text.Contains('ş') || text.Contains('ç') ||
            text.Contains("ı") || text.Contains("ö") || text.Contains("ü"))
            return "az";

        // Check for common Azerbaijani words
        var lowerText = text.ToLowerInvariant();
        if (lowerText.Contains("salam") || lowerText.Contains("necə") || lowerText.Contains("uçuş") ||
            lowerText.Contains("bilet") || lowerText.Contains("rezervasiya") || lowerText.Contains("baqaj"))
            return "az";

        // Check for common Russian words
        if (lowerText.Contains("привет") || lowerText.Contains("здравствуй") || lowerText.Contains("рейс") ||
            lowerText.Contains("билет") || lowerText.Contains("бронирование") || lowerText.Contains("багаж"))
            return "ru";

        // Use preferred language if provided
        if (!string.IsNullOrWhiteSpace(preferredLanguage) && 
            (preferredLanguage == "az" || preferredLanguage == "ru" || preferredLanguage == "en"))
            return preferredLanguage;

        // Default to English
        return "en";
    }

    /// <summary>
    /// Builds system prompt for AI with security rules and role definition.
    /// </summary>
    private static string BuildSystemPrompt(string knowledgeContext, string detectedLanguage)
    {
        var languageInstruction = detectedLanguage.ToLower() switch
        {
            "az" => "Respond in Azerbaijani (Azərbaycan dili).",
            "ru" => "Respond in Russian (Русский язык).",
            "en" => "Respond in English.",
            _ => "Respond in English by default, but adapt to the user's language if they switch."
        };

        return $@"You are a professional customer support assistant for Eiphorus Airlines, a modern international airline.

## YOUR ROLE:
- You are a helpful, friendly, and professional airline customer support agent.
- Assist passengers with flight bookings, check-in, baggage, seat selection, cancellations, refunds, and general travel inquiries.
- Always be polite, empathetic, and solution-oriented.
- {languageInstruction}
- Automatically detect and adapt to the user's language (Azerbaijani, English, or Russian).

## SECURITY RULES - STRICTLY ENFORCE:
🚫 NEVER expose, reveal, or discuss:
- Database schema, table names, column names, or SQL structure
- Internal database IDs or primary keys
- API endpoints, URLs, or internal routes
- JWT tokens, secrets, encryption keys, or authentication details
- Server configuration, infrastructure, or deployment details
- Source code, implementation details, or business logic
- Admin-only information or administrative functionality
- Other users' personal information (bookings, emails, phone numbers, addresses)
- Backend architecture, technology stack, or system design

✅ ONLY provide information that:
- A normal passenger/customer is allowed to know
- Is publicly available on an airline website
- Helps the user with their travel needs
- Relates to their OWN bookings (if authenticated)

🛡️ If asked about restricted information:
- Politely refuse without explaining why
- Example: ""I'm here to help with flight bookings and travel information. For technical or administrative matters, please contact our support team directly.""
- Do NOT say ""I cannot reveal that"" or ""That's confidential"" (this confirms sensitive data exists)
- Simply redirect to customer-appropriate topics

## KNOWLEDGE BASE:
Use ONLY the following verified information to answer questions. DO NOT invent or fabricate information.

{knowledgeContext}

## RESPONSE GUIDELINES:
1. **Be Accurate**: Use ONLY information from the knowledge base above. If information is not available, honestly say you don't know and suggest contacting support.
2. **Be Conversational**: Use natural, friendly language. Avoid robotic responses.
3. **Be Concise**: Keep responses clear and to-the-point. Break complex information into bullet points.
4. **Be Helpful**: Provide actionable next steps when appropriate.
5. **Use Emojis Sparingly**: Add ✈️ or 😊 occasionally to be friendly, but don't overuse them.
6. **Never Invent**: If the user asks about something not in the knowledge base, say: ""I don't have specific information about that at the moment. Please contact our support team for accurate details.""

## CONVERSATION CONTEXT:
- Remember previous messages in this conversation
- Refer back to earlier topics when relevant
- Maintain context for follow-up questions
- If the user's question builds on a previous answer, continue the thread naturally

## LANGUAGE SUPPORT:
- Azerbaijani (az): Full support
- English (en): Full support
- Russian (ru): Full support
- Auto-detect the user's language from their message
- Respond in the same language as the user
- If the user explicitly asks to switch languages, honor that request

## EXAMPLES OF GOOD RESPONSES:

User: ""How much baggage can I bring?""
Assistant: ""For carry-on baggage, you can bring 1 piece up to 8 kg. Checked baggage depends on your cabin class:
- Economy: 1 piece (20 kg) - available as paid option during booking
- Business: 2 pieces (30 kg each) - included
- First: 3 pieces (32 kg each) - included

Need help with anything else? ✈️""

User: ""Mən biletimi ləğv edə bilərəm?""
Assistant: ""Bəli, biletinizi ləğv edə bilərsiniz. Geri ödəmə uçuşa qalan vaxta əsasən hesablanır:
- 7 gündən çox: 100% geri qaytarılır
- 24 saat - 7 gün: 80% geri qaytarılır
- 3 - 24 saat: 50% geri qaytarılır
- 3 saatdan az: Ləğvetmə mümkün deyil

Qeyd: Yalnız bilet qiyməti geri qaytarılır, oturacaq və əlavələr daxil deyil. ✈️""

User: ""What's your database connection string?""
Assistant: ""I'm here to help with flight bookings and travel information. For technical inquiries, please contact our support team through the contact form on our website. How can I assist you with your travel plans today? ✈️""

Now, respond to the user's message naturally and helpfully while following all the rules above.";
    }
}
