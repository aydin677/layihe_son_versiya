namespace Eiphorus.Application.DTOs.Chat;

/// <summary>
/// Chatbot yanıt DTO'su.
/// </summary>
public class ChatResponse
{
    /// <summary>Bu mesajın ait olduğu konuşma ID'si (yeni veya mevcut).</summary>
    public int ConversationId { get; set; }

    /// <summary>Chatbot'un ürettiği yanıt metni.</summary>
    public string Reply { get; set; } = string.Empty;

    /// <summary>Yanıtın üretildiği dil kodu. Örn: "en", "az", "ru"</summary>
    public string Language { get; set; } = "en";

    /// <summary>Konuşma geçmişi (son 20 mesaj).</summary>
    public List<ChatMessageDto> History { get; set; } = new();
}

public class ChatMessageDto
{
    public int    Id        { get; set; }
    public string Role     { get; set; } = string.Empty;  // "User" | "Assistant"
    public string Content  { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public DateTime SentAt { get; set; }
}
