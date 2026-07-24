namespace Eiphorus.Domain.Entities;

/// <summary>
/// 24/7 Support chatbot konuşma oturumu.
/// Giriş yapmış veya anonim kullanıcı başlatabilir.
/// </summary>
public class ChatConversation
{
    public int Id { get; set; }

    /// <summary>Giriş yapmış kullanıcı varsa bağlanır, anonim ise null.</summary>
    public string? UserId { get; set; }
    public AppUser? User  { get; set; }

    /// <summary>Anonim kullanıcılar için browser session kimliği.</summary>
    public string SessionId { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt  { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
