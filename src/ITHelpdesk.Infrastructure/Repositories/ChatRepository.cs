
using ITHelpdesk.Application.Interfaces.Repositories;
using ITHelpdesk.Domain.Entities.Chat;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITHelpdesk.Infrastructure.Repositories;

public class ChatRepository : IChatRepository
{
    private readonly AppDbContext _context;

    public ChatRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Conversation?> GetConversationBetweenUsersAsync(
        Guid user1Id,
        Guid user2Id,
        CancellationToken cancellationToken = default)
    {
        return _context.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(
                c =>
                    (c.User1Id == user1Id && c.User2Id == user2Id) ||
                    (c.User1Id == user2Id && c.User2Id == user1Id),
                cancellationToken);
    }

    public Task<Conversation?> GetConversationByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        return _context.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(
                c => c.Id == conversationId,
                cancellationToken);
    }

    public Task<Conversation?> GetConversationForUserAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Conversations
            .AsNoTracking()
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(
                c => c.Id == conversationId &&
                     c.Participants.Any(p => p.UserId == userId),
                cancellationToken);
    }

    public async Task<IReadOnlyList<Conversation>> GetUserConversationsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _context.Conversations
            .AsNoTracking()
            .Where(c => c.User1Id == userId || c.User2Id == userId)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ThenBy(c => c.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(c => c.Participants)
            .ToListAsync(cancellationToken);
    }

    public Task<Conversation?> GetConversationForUserForUpdateAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(
                c => c.Id == conversationId &&
                     c.Participants.Any(p => p.UserId == userId),
                cancellationToken);
    }

    public Task<ConversationParticipant?> GetParticipantForUpdateAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.ConversationParticipants
            .FirstOrDefaultAsync(
                p => p.ConversationId == conversationId &&
                     p.UserId == userId,
                cancellationToken);
    }

    public Task<int> CountUserConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Conversations
            .CountAsync(
                c => c.User1Id == userId || c.User2Id == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        Guid conversationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _context.ChatMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }


    public Task<ChatMessage?> GetMessageForUpdateAsync(
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        return _context.ChatMessages
            .FirstOrDefaultAsync(
                m => m.Id == messageId,
                cancellationToken);
    }

    public Task<int> CountMessagesAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        return _context.ChatMessages
            .CountAsync(
                m => m.ConversationId == conversationId,
                cancellationToken);
    }

    public async Task AddConversationAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        await _context.Conversations.AddAsync(
            conversation,
            cancellationToken);
    }

    public async Task AddParticipantAsync(
        ConversationParticipant participant,
        CancellationToken cancellationToken = default)
    {
        await _context.ConversationParticipants.AddAsync(
            participant,
            cancellationToken);
    }

    public async Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default)
    {
        await _context.ChatMessages.AddAsync(
            message,
            cancellationToken);
    }

    public Task UpdateConversationAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        conversation.UpdatedAt = DateTime.UtcNow;

        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateParticipantAsync(
        ConversationParticipant participant,
        CancellationToken cancellationToken = default)
    {
        participant.UpdatedAt = DateTime.UtcNow;

        return _context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
