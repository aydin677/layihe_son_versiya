using Eiphorus.Domain.Enums;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Chatbot konuşmasındaki tek bir mesaj.
/// Role: User (kullanıcı mesajı) veya Assistant (chatbot cevabı).
/// </summary>
public class ChatMessage
{
    public int Id { get; set; }

    public int ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;

    public MessageRole Role { get; set; }

    public string Content { get; set; } = string.Empty;

    /// <summary>Kullanıcının mesajını yazdığı dil kodu. Örn: en, az, ru, de</summary>
    public string DetectedLanguage { get; set; } = "en";

    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
