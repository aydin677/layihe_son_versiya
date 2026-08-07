using System.ComponentModel.DataAnnotations;

namespace Eiphorus.Application.DTOs.Chat;

/// <summary>
/// Kullanıcının chatbot'a gönderdiği mesaj isteği.
/// </summary>
public class ChatRequest
{
    /// <summary>
    /// Anonim kullanıcılar için frontend'in ürettiği UUID session ID.
    /// Giriş yapılmışsa null gönderilir — userId token'dan alınır.
    /// </summary>
    public string? SessionId { get; set; }

    /// <summary>Devam eden konuşma ID'si. İlk mesajda null — backend yeni konuşma açar.</summary>
    public int? ConversationId { get; set; }

    /// <summary>Kullanıcının gönderdiği mesaj metni.</summary>
    [Required(ErrorMessage = "Message is required")]
    [StringLength(500, ErrorMessage = "Message cannot exceed 500 characters")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// UI dili tercihi: "az", "en", "ru".
    /// Chatbot yanıt dilini belirlemek için kullanılır.
    /// Null ise mesajdan otomatik tespit edilir.
    /// </summary>
    public string? PreferredLanguage { get; set; }
}
