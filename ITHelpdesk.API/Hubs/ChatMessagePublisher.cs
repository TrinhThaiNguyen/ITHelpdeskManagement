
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
}
