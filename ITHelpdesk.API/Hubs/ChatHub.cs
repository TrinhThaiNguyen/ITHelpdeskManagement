
using ITHelpdesk.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace ITHelpdesk.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatRepository _chatRepository;

    public ChatHub(IChatRepository chatRepository)
    {
        _chatRepository = chatRepository;
    }

    public override async Task OnConnectedAsync()
    {
        var userIdValue = Context.User?.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetUserGroup(userId));

        await base.OnConnectedAsync();
    }

    public async Task JoinConversation(Guid conversationId)
    {
        var userIdValue = Context.User?.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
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
        var userIdValue = Context.User?.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        if (!Guid.TryParse(userIdValue, out var userId))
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

    public static string GetUserGroup(Guid userId)
    {
        return $"user:{userId}";
    }

    public static string GetConversationGroup(Guid conversationId)
    {
        return $"conversation:{conversationId}";
    }
}
