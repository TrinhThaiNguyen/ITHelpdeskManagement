
using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.DTOs.Pagination;

namespace ITHelpdesk.Application.Interfaces.Services;

public interface IChatService
{
    Task<ConversationResponse> GetOrCreateConversationAsync(
        Guid currentUserId,
        Guid recipientId,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ConversationResponse>> GetConversationsAsync(
        Guid currentUserId,
        ConversationQueryParameters parameters,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ChatMessageResponse>> GetMessagesAsync(
        Guid currentUserId,
        Guid conversationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ChatMessageResponse> SendMessageAsync(
        Guid currentUserId,
        Guid conversationId,
        CreateMessageRequest request,
        CancellationToken cancellationToken = default);

    Task MarkAsDeliveredAsync(
        Guid currentUserId,
        Guid messageId,
        CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(
        Guid currentUserId,
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<ChatMessageResponse> UpdateMessageAsync(
        Guid currentUserId,
        Guid messageId,
        CreateMessageRequest request,
    CancellationToken cancellationToken = default);

    Task DeleteMessageAsync(
        Guid currentUserId,
        Guid messageId,
        CancellationToken cancellationToken = default);
}