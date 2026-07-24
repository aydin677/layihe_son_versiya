using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// IChatRepository EF Core implementasyonu.
/// </summary>
public class ChatRepository : IChatRepository
{
    private readonly AppDbContext _context;

    public ChatRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ChatConversation> CreateConversationAsync(
        string? userId,
        string  sessionId,
        CancellationToken cancellationToken = default)
    {
        var conversation = new ChatConversation
        {
            UserId    = userId,
            SessionId = sessionId,
            StartedAt = DateTime.UtcNow
        };

        _context.ChatConversations.Add(conversation);
        await _context.SaveChangesAsync(cancellationToken);
        return conversation;
    }

    public async Task<ChatConversation?> GetConversationAsync(
        int conversationId,
        CancellationToken cancellationToken = default)
        => await _context.ChatConversations
            .Include(c => c.Messages.OrderBy(m => m.SentAt))
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);

    public async Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        _context.ChatMessages.Add(message);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<ChatMessage>> GetRecentMessagesAsync(
        int conversationId,
        int count             = 20,
        CancellationToken cancellationToken = default)
        => await _context.ChatMessages
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.SentAt)
            .Take(count)
            .OrderBy(m => m.SentAt)
            .ToListAsync(cancellationToken);
}
