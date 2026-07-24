using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Chatbot konuşma ve mesaj veritabanı işlemleri.
/// </summary>
public interface IChatRepository
{
    /// <summary>Yeni konuşma oturumu oluşturur.</summary>
    Task<ChatConversation> CreateConversationAsync(
        string? userId,
        string  sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>ID ile mevcut konuşmayı getirir (Messages dahil).</summary>
    Task<ChatConversation?> GetConversationAsync(
        int conversationId,
        CancellationToken cancellationToken = default);

    /// <summary>Konuşmaya mesaj ekler.</summary>
    Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>Bir konuşmanın son N mesajını getirir (kronolojik sıra).</summary>
    Task<IEnumerable<ChatMessage>> GetRecentMessagesAsync(
        int conversationId,
        int  count             = 20,
        CancellationToken cancellationToken = default);
}
