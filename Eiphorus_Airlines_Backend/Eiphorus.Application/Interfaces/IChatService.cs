using Eiphorus.Application.DTOs.Chat;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Eiphorus Airlines chatbot servis contract'ı.
/// </summary>
public interface IChatService
{
    /// <summary>
    /// Kullanıcı mesajını işler ve chatbot yanıtını üretir.
    /// Dili otomatik tespit eder, sadece airline konularına cevap verir.
    /// </summary>
    Task<ChatResponse> SendMessageAsync(
        ChatRequest request,
        string?     userId,
        CancellationToken cancellationToken = default);

    /// <summary>Bir konuşmanın geçmişini getirir.</summary>
    Task<IEnumerable<ChatMessageDto>> GetHistoryAsync(
        int conversationId,
        CancellationToken cancellationToken = default);
}
