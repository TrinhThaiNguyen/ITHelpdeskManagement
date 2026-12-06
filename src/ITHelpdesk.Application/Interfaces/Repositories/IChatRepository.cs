
using ITHelpdesk.Domain.Entities.Chat;

namespace ITHelpdesk.Application.Interfaces.Repositories;

public interface IChatRepository
{
    Task<Conversation?> GetConversationBetweenUsersAsync(
        Guid user1Id,
        Guid user2Id,
        CancellationToken cancellationToken = default);

    Task<Conversation?> GetConversationByIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<Conversation?> GetConversationForUserAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Conversation>> GetUserConversationsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountUserConversationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        Guid conversationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountMessagesAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task AddConversationAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default);

    Task AddMessageAsync(
        ChatMessage message,
        CancellationToken cancellationToken = default);

    Task UpdateConversationAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default);

    Task UpdateParticipantAsync(
        ConversationParticipant participant,
        CancellationToken cancellationToken = default);

    Task AddParticipantAsync(
        ConversationParticipant participant,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<Conversation?> GetConversationForUserForUpdateAsync(
        Guid conversationId,
        Guid userId,
    CancellationToken cancellationToken = default);

    Task<ConversationParticipant?> GetParticipantForUpdateAsync(
        Guid conversationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ChatMessage?> GetMessageForUpdateAsync(
        Guid messageId,
        CancellationToken cancellationToken = default);
}
