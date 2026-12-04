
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

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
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
}
