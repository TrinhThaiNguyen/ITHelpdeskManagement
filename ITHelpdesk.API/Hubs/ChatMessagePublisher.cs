
using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.Interfaces.Services;
using Microsoft.AspNetCore.SignalR;

namespace ITHelpdesk.API.Hubs;

public class ChatMessagePublisher : IChatMessagePublisher
{
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatMessagePublisher(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task PublishMessageAsync(
        ChatMessageResponse message,
        Guid recipientUserId,
        CancellationToken cancellationToken = default)
    {
        // Gửi tin nhắn đến các client đang mở cuộc trò chuyện.
        await _hubContext.Clients
            .Group(ChatHub.GetConversationGroup(message.ConversationId))
            .SendAsync(
                "ReceiveMessage",
                message,
                cancellationToken);

        // Gửi thông báo riêng đến tất cả kết nối của người nhận.
        await _hubContext.Clients
            .Group(ChatHub.GetUserGroup(recipientUserId))
            .SendAsync(
                "NewMessageNotification",
                new
                {
                    message.ConversationId,
                    message.SenderId,
                    message.SenderName,
                    message.SentAt
                },
                cancellationToken);
    }

    public async Task PublishMessageUpdatedAsync(
        ChatMessageResponse message,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group(ChatHub.GetConversationGroup(message.ConversationId))
            .SendAsync(
                "MessageUpdated",
                message,
                cancellationToken);
    }

    public async Task PublishMessageDeletedAsync(
        Guid conversationId,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group(ChatHub.GetConversationGroup(conversationId))
            .SendAsync(
                "MessageDeleted",
                new
                {
                    MessageId = messageId,
                    ConversationId = conversationId
                },
                cancellationToken);
    }

    public async Task PublishMessageDeliveredAsync(
        Guid senderUserId,
        Guid conversationId,
        Guid messageId,
        DateTime deliveredAt,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group(ChatHub.GetUserGroup(senderUserId))
            .SendAsync(
                "MessageDelivered",
                new
                {
                    MessageId = messageId,
                    ConversationId = conversationId,
                    DeliveredAt = deliveredAt
                },
                cancellationToken);
    }

    public async Task PublishMessageSeenAsync(
        Guid senderUserId,
        Guid conversationId,
        Guid messageId,
        DateTime readAt,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group(ChatHub.GetUserGroup(senderUserId))
            .SendAsync(
                "MessageSeen",
                new
                {
                    MessageId = messageId,
                    ConversationId = conversationId,
                    ReadAt = readAt
                },
                cancellationToken);
    }
}
