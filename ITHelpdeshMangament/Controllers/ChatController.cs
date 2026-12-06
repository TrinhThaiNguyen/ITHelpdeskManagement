using ITHelpdeshMangament.Models.Chat;
using ITHelpdeshMangament.Services.Chat;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace ITHelpdeshMangament.Controllers;

public class ChatController : Controller
{
    private readonly ChatApiService _chatApiService;
    private readonly IConfiguration _configuration;


    public ChatController(
        ChatApiService chatApiService,
        IConfiguration configuration)
    {
        _chatApiService = chatApiService;
        _configuration = configuration;
    }

    private bool IsChatAuthorized()
    {
        var token = HttpContext.Session.GetString("AccessToken");
        var expiresAt = HttpContext.Session.GetString("ExpiresAtUtc");
        var roles = HttpContext.Session.GetString("Roles");

        if (string.IsNullOrWhiteSpace(token) ||
            !DateTime.TryParse(
                expiresAt,
                null,
                DateTimeStyles.RoundtripKind,
                out var expiration) ||
            expiration <= DateTime.UtcNow)
        {
            HttpContext.Session.Clear();
            return false;
        }

        return (roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        Guid? conversationId,
        CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return RedirectToAction("Login", "Account");

        var model = new ChatViewModel
        {
            SelectedConversationId = conversationId,
            CurrentUserId = Guid.TryParse(
                HttpContext.Session.GetString("UserId"),
                out var userId)
                    ? userId
                    : Guid.Empty
        };

        try
        {
            var conversations = await _chatApiService
                .GetConversationsAsync(
                    1,
                    50,
                    cancellationToken);

            model.Conversations = conversations.Items;

            if (conversationId.HasValue &&
                conversationId.Value != Guid.Empty)
            {
                var messages = await _chatApiService.GetMessagesAsync(
                    conversationId.Value,
                    1,
                    50,
                    cancellationToken);

                model.Messages = messages.Items;
                model.MessagePageNumber = messages.PageNumber;
                model.MessageTotalPages = messages.TotalPages;
                model.HasPreviousMessages = messages.HasNextPage;
                model.HasNextMessages = messages.HasPreviousPage;

                await _chatApiService.MarkAsReadAsync(
                    conversationId.Value,
                    cancellationToken);
            }
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load chat. Please try again.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The chat request timed out.";
        }
        catch (KeyNotFoundException)
        {
            TempData["ErrorMessage"] =
                "The conversation could not be found.";

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult SignalRConfig()
    {
        if (!IsChatAuthorized())
            return Unauthorized();

        var accessToken = HttpContext.Session.GetString("AccessToken");
        var baseUrl = _configuration["ApiSettings:BaseUrl"];

        if (string.IsNullOrWhiteSpace(accessToken) ||
            !Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp &&
             baseUri.Scheme != Uri.UriSchemeHttps))
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Chat configuration is unavailable." });
        }

        var hubUrl = new Uri(baseUri, "/hubs/chat").ToString();

        Response.Headers.CacheControl = "no-store";

        return Json(new
        {
            accessToken,
            hubUrl
        });
    }

    [HttpGet]
    public async Task<IActionResult> SearchUsers(
        string? searchTerm,
        int pageNumber = 1,
        CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized();

        try
        {
            var result = await _chatApiService.SearchUsersAsync(
                searchTerm,
                pageNumber,
                20,
                cancellationToken);

            return Json(result);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return Unauthorized();
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to search users." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartConversation(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return RedirectToAction("Login", "Account");

        try
        {
            var conversation =
                await _chatApiService.GetOrCreateConversationAsync(
                    recipientId,
                    cancellationToken);

            if (conversation == null)
            {
                TempData["ErrorMessage"] =
                    "Unable to open conversation.";

                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(Index), new
            {
                conversationId = conversation.Id
            });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (ArgumentException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to start conversation.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessage(
        Guid conversationId,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return RedirectToAction("Login", "Account");

        if (string.IsNullOrWhiteSpace(content) ||
            content.Trim().Length > 4000)
        {
            TempData["ErrorMessage"] =
                "Message must contain between 1 and 4000 characters.";

            return RedirectToAction(nameof(Index), new
            {
                conversationId
            });
        }

        try
        {
            await _chatApiService.SendMessageAsync(
                conversationId,
                new CreateMessageRequest
                {
                    Content = content
                },
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (ArgumentException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (KeyNotFoundException)
        {
            TempData["ErrorMessage"] =
                "Conversation not found.";
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to send message.";
        }

        return RedirectToAction(nameof(Index), new
        {
            conversationId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessageAjax(
    Guid conversationId,
    string content,
    CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized(new { message = "Session expired." });

        if (conversationId == Guid.Empty)
            return BadRequest(new { message = "Invalid conversation." });

        if (string.IsNullOrWhiteSpace(content) ||
            content.Trim().Length > 4000)
        {
            return BadRequest(new
            {
                message = "Message must contain between 1 and 4000 characters."
            });
        }

        try
        {
            var sentMessage = await _chatApiService.SendMessageAsync(
                conversationId,
                new CreateMessageRequest
                {
                    Content = content.Trim()
                },
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = sentMessage
            });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return Unauthorized(new { message = "Session expired." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to send message." });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "The request timed out." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditMessageAjax(
    Guid messageId,
    string content,
    CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized(new { message = "Session expired." });

        if (messageId == Guid.Empty)
            return BadRequest(new { message = "Invalid message." });

        if (string.IsNullOrWhiteSpace(content) ||
            content.Trim().Length > 4000)
        {
            return BadRequest(new
            {
                message = "Message must contain between 1 and 4000 characters."
            });
        }

        try
        {
            var updatedMessage = await _chatApiService.UpdateMessageAsync(
                messageId,
                new CreateMessageRequest
                {
                    Content = content.Trim()
                },
                cancellationToken);

            if (updatedMessage == null)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    new { message = "Unable to update message." });
            }

            return Ok(new
            {
                success = true,
                message = updatedMessage
            });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return Unauthorized(new { message = "Session expired." });
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return BadRequest(new { message = "Invalid message content." });

            if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                return NotFound(new { message = "Message not found." });

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to update message." });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "The request timed out." });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMessageAjax(
    Guid messageId,
    CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized(new { message = "Session expired." });

        if (messageId == Guid.Empty)
            return BadRequest(new { message = "Invalid message." });

        try
        {
            await _chatApiService.DeleteMessageAsync(
                messageId,
                cancellationToken);

            return Ok(new
            {
                success = true,
                messageId
            });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return Unauthorized(new { message = "Session expired." });
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
                return BadRequest(new { message = "Message cannot be deleted." });

            if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                return NotFound(new { message = "Message not found." });

            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to delete message." });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "The request timed out." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> LoadMessages(
    Guid conversationId,
    int pageNumber = 1,
    CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized(new { message = "Session expired." });

        if (conversationId == Guid.Empty || pageNumber < 1)
        {
            return BadRequest(new
            {
                message = "Invalid conversation or page number."
            });
        }

        try
        {
            var messages = await _chatApiService.GetMessagesAsync(
                conversationId,
                pageNumber,
                50,
                cancellationToken);

            return Json(new
            {
                items = messages.Items,
                pageNumber = messages.PageNumber,
                totalPages = messages.TotalPages,
                hasOlderMessages = messages.HasNextPage
            });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();

            return Unauthorized(new { message = "Session expired." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to load messages." });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "The request timed out." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount(
    CancellationToken cancellationToken = default)
    {
        if (!IsChatAuthorized())
            return Unauthorized();

        try
        {
            var unreadCount = await _chatApiService.GetUnreadCountAsync(
                cancellationToken);

            return Json(new { unreadCount });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();

            return Unauthorized(new { message = "Session expired." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Unable to load unread count." });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new { message = "The request timed out." });
        }
    }
}
