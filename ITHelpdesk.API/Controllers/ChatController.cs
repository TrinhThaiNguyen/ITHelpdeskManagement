
using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ITHelpdesk.API.Controllers;

[Route("api/chat")]
[ApiController]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly IChatDirectoryService _chatDirectoryService;

    public ChatController(
        IChatService chatService,
        IChatDirectoryService chatDirectoryService)
    {
        _chatService = chatService;
        _chatDirectoryService = chatDirectoryService;
    }

    private Guid CurrentUserId
    {
        get
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? User.FindFirstValue("sub");

            return Guid.TryParse(userId, out var id)
                ? id
                : Guid.Empty;
        }
    }

    // Search users for direct messaging
    [HttpGet("users")]
    public async Task<IActionResult> SearchUsers(
        [FromQuery] string? searchTerm,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _chatDirectoryService.SearchUsersAsync(
                CurrentUserId,
                searchTerm,
                pageNumber,
                pageSize,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Create or get a direct conversation
    [HttpPost("conversations/{recipientId:guid}")]
    public async Task<IActionResult> GetOrCreateConversation(
        Guid recipientId,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _chatService.GetOrCreateConversationAsync(
                CurrentUserId,
                recipientId,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Get my conversations
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var parameters = new ConversationQueryParameters
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var result = await _chatService.GetConversationsAsync(
                CurrentUserId,
                parameters,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }


    // Get total unread messages across all conversations
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(
        CancellationToken cancellationToken = default)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            const int pageSize = 100;
            var pageNumber = 1;
            var totalUnreadCount = 0;
            var totalPages = 1;

            do
            {
                var parameters = new ConversationQueryParameters
                {
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };

                var result = await _chatService.GetConversationsAsync(
                    CurrentUserId,
                    parameters,
                    cancellationToken);

                totalUnreadCount += result.Items.Sum(
                    conversation => conversation.UnreadCount);

                totalPages = result.TotalPages;
                pageNumber++;
            }
            while (pageNumber <= totalPages);

            return Ok(new
            {
                unreadCount = totalUnreadCount
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Get conversation message history
    [HttpGet("conversations/{conversationId:guid}/messages")]
    public async Task<IActionResult> GetMessages(
        Guid conversationId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _chatService.GetMessagesAsync(
                CurrentUserId,
                conversationId,
                pageNumber,
                pageSize,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Send a message
    [HttpPost("conversations/{conversationId:guid}/messages")]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        [FromBody] CreateMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _chatService.SendMessageAsync(
                CurrentUserId,
                conversationId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Mark conversation as read
    [HttpPatch("conversations/{conversationId:guid}/read")]
    public async Task<IActionResult> MarkAsRead(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            await _chatService.MarkAsReadAsync(
                CurrentUserId,
                conversationId,
                cancellationToken);

            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Edit my own message
    [HttpPut("messages/{messageId:guid}")]
    public async Task<IActionResult> UpdateMessage(
        Guid messageId,
        [FromBody] CreateMessageRequest request,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            var result = await _chatService.UpdateMessageAsync(
                CurrentUserId,
                messageId,
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = ex.Message });
        }
    }

    // Delete my own message
    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(
        Guid messageId,
        CancellationToken cancellationToken)
    {
        if (CurrentUserId == Guid.Empty)
            return Unauthorized();

        try
        {
            await _chatService.DeleteMessageAsync(
                CurrentUserId,
                messageId,
                cancellationToken);

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = ex.Message });
        }
    }
}
