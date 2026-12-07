
using ITHelpdesk.Application.DTOs.Chat;

namespace ITHelpdesk.Application.Interfaces.Services;

public interface IChatMessagePublisher
{
    Task PublishMessageAsync(
        ChatMessageResponse message,
        Guid recipientUserId,
        CancellationToken cancellationToken = default);

    Task PublishMessageUpdatedAsync(
        ChatMessageResponse message,
        CancellationToken cancellationToken = default);

    Task PublishMessageDeletedAsync(
        Guid conversationId,
        Guid messageId,
        CancellationToken cancellationToken = default);

    Task PublishMessageDeliveredAsync(
        Guid senderUserId,
        Guid conversationId,
        Guid messageId,
        DateTime deliveredAt,
        CancellationToken cancellationToken = default);

    Task PublishMessageSeenAsync(
    Guid senderUserId,
    Guid conversationId,
    Guid messageId,
    DateTime readAt,
    CancellationToken cancellationToken = default);
}
