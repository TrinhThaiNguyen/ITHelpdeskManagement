
using ITHelpdesk.API.Services;
using ITHelpdesk.Application.Interfaces.Repositories;
using ITHelpdesk.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace ITHelpdesk.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatRepository _chatRepository;
    private readonly ChatPresenceTracker _presenceTracker;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly IChatService _chatService;

    public ChatHub(
        IChatRepository chatRepository,
        ChatPresenceTracker presenceTracker,
        IHubContext<ChatHub> hubContext,
        IChatService chatService)
    {
        _chatRepository = chatRepository;
        _presenceTracker = presenceTracker;
        _hubContext = hubContext;
        _chatService = chatService;
    }

    public override async Task OnConnectedAsync()
    {
        if (!TryGetUserId(out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetUserGroup(userId));

        var isFirstConnection = _presenceTracker.AddConnection(
            userId,
            Context.ConnectionId);

        if (isFirstConnection)
        {
            await _hubContext.Clients.All.SendAsync(
                "UserOnline",
                userId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (TryGetUserId(out var userId))
        {
            var isLastConnection = _presenceTracker.RemoveConnection(
                userId,
                Context.ConnectionId);

            if (isLastConnection)
            {
                await _hubContext.Clients.All.SendAsync(
                    "UserOffline",
                    userId);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinConversation(Guid conversationId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        var conversation = await _chatRepository
            .GetConversationForUserAsync(
                conversationId,
                userId,
                Context.ConnectionAborted);

        if (conversation == null)
        {
            throw new HubException(
                "Conversation not found or access denied.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetConversationGroup(conversationId));
    }

    public async Task LeaveConversation(Guid conversationId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        var conversation = await _chatRepository
            .GetConversationForUserAsync(
                conversationId,
                userId,
                Context.ConnectionAborted);

        if (conversation == null)
        {
            throw new HubException(
                "Conversation not found or access denied.");
        }

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            GetConversationGroup(conversationId));
    }

    public IReadOnlyCollection<Guid> GetOnlineUsers()
    {
        return _presenceTracker.GetOnlineUsers();
    }

    public async Task AcknowledgeMessageDelivered(Guid messageId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        try
        {
            await _chatService.MarkAsDeliveredAsync(
                userId,
                messageId,
                Context.ConnectionAborted);
        }
        catch (KeyNotFoundException)
        {
            throw new HubException(
                "Message receipt not found or access denied.");
        }
    }

    public async Task AcknowledgeConversationRead(Guid conversationId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        try
        {
            await _chatService.MarkAsReadAsync(
                userId,
                conversationId,
                Context.ConnectionAborted);
        }
        catch (KeyNotFoundException)
        {
            throw new HubException(
                "Conversation not found or access denied.");
        }
        catch (InvalidOperationException)
        {
            throw new HubException(
                "Conversation participant was not found.");
        }
    }

    public async Task StartTyping(Guid conversationId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        var conversation = await _chatRepository
            .GetConversationForUserAsync(
                conversationId,
                userId,
                Context.ConnectionAborted);

        if (conversation == null)
        {
            throw new HubException(
                "Conversation not found or access denied.");
        }

        await Clients.Group(GetConversationGroup(conversationId))
            .SendAsync(
                "UserTyping",
                new
                {
                    ConversationId = conversationId,
                    UserId = userId
                },
                Context.ConnectionAborted);
    }

    public async Task StopTyping(Guid conversationId)
    {
        if (!TryGetUserId(out var userId))
        {
            throw new HubException("Invalid user identity.");
        }

        var conversation = await _chatRepository
            .GetConversationForUserAsync(
                conversationId,
                userId,
                Context.ConnectionAborted);

        if (conversation == null)
        {
            throw new HubException(
                "Conversation not found or access denied.");
        }

        await Clients.Group(GetConversationGroup(conversationId))
            .SendAsync(
                "UserStoppedTyping",
                new
                {
                    ConversationId = conversationId,
                    UserId = userId
                },
                Context.ConnectionAborted);
    }


    private bool TryGetUserId(out Guid userId)
    {
        var userIdValue = Context.User?.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        return Guid.TryParse(userIdValue, out userId);
    }

    public static string GetUserGroup(Guid userId)
    {
        return $"user:{userId}";
    }

    public static string GetConversationGroup(Guid conversationId)
    {
        return $"conversation:{conversationId}";
    }
}
