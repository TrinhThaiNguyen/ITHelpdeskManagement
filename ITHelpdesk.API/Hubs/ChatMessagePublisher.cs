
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

    public Task PublishMessageAsync(
        ChatMessageResponse message,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients
            .Group(ChatHub.GetConversationGroup(message.ConversationId))
            .SendAsync(
                "ReceiveMessage",
                message,
                cancellationToken);
    }
}
