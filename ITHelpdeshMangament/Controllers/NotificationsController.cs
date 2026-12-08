
using ITHelpdeshMangament.Models.Notifications;
using ITHelpdeshMangament.Services;
using ITHelpdeshMangament.Services.Notifications;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net;

namespace ITHelpdeshMangament.Controllers;

public class NotificationsController : Controller
{
    private readonly NotificationApiService _notificationApiService;
    private readonly IConfiguration _configuration;
    private readonly SessionTokenService _sessionTokenService;

    public NotificationsController(
        NotificationApiService notificationApiService,
        IConfiguration configuration,
        SessionTokenService sessionTokenService)
    {
        _notificationApiService = notificationApiService;
        _configuration = configuration;
        _sessionTokenService = sessionTokenService;
    }

    private bool IsNotificationAuthorized()
    {
        var accessToken = HttpContext.Session.GetString("AccessToken");
        var refreshToken = HttpContext.Session.GetString("RefreshToken");
        var refreshExpiresAt = HttpContext.Session.GetString(
            "RefreshTokenExpiresAtUtc");
        var roles = HttpContext.Session.GetString("Roles");

        // Access Token may have expired, but the Refresh Token
        // can still be used to obtain a new one.
        if (string.IsNullOrWhiteSpace(accessToken) ||
            string.IsNullOrWhiteSpace(refreshToken) ||
            !DateTime.TryParse(
                refreshExpiresAt,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var expiration) ||
            expiration.ToUniversalTime() <= DateTime.UtcNow)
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
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            var model = await _notificationApiService
                .GetMyNotificationsAsync(
                    page,
                    10,
                    cancellationToken);

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load notifications. Please try again.";

            return View(new NotificationListViewModel
            {
                Page = Math.Max(1, page)
            });
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The notification request timed out.";

            return View(new NotificationListViewModel
            {
                Page = Math.Max(1, page)
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            await _notificationApiService.MarkAsReadAsync(
                id,
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to mark notification as read.";
        }

        return RedirectToAction(nameof(Index), new
        {
            page = Math.Max(1, page)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(
        CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            await _notificationApiService.MarkAllAsReadAsync(
                cancellationToken);

            TempData["SuccessMessage"] =
                "All notifications have been marked as read.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to mark all notifications as read.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(
        Guid id,
        Guid? referenceId,
        CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        try
        {
            await _notificationApiService.MarkAsReadAsync(
                id,
                cancellationToken);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to update notification status.";
        }

        if (!referenceId.HasValue ||
            referenceId.Value == Guid.Empty)
        {
            return RedirectToAction(nameof(Index));
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        return isRequester
            ? RedirectToAction("MyTicketDetails", "Tickets",
                new { id = referenceId.Value })
            : RedirectToAction("Details", "Tickets",
                new { id = referenceId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount(
    CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return Unauthorized();
        }

        try
        {
            var count = await _notificationApiService
                .GetUnreadCountAsync(cancellationToken);

            return Json(new { unreadCount = count });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return Unauthorized();
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                (int)(HttpStatusCode.ServiceUnavailable),
                new { message = "Unable to retrieve unread count." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> SignalRConfig(
     CancellationToken cancellationToken = default)
    {
        if (!IsNotificationAuthorized())
        {
            return Unauthorized();
        }

        try
        {
            var accessToken = await _sessionTokenService
                .GetValidAccessTokenAsync(cancellationToken);

            var hubUrl = _configuration["ApiSettings:SignalRHubUrl"];

            if (string.IsNullOrWhiteSpace(accessToken) ||
                string.IsNullOrWhiteSpace(hubUrl) ||
                !Uri.TryCreate(hubUrl, UriKind.Absolute, out var hubUri) ||
                (hubUri.Scheme != Uri.UriSchemeHttp &&
                 hubUri.Scheme != Uri.UriSchemeHttps))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            Response.Headers.CacheControl = "no-store";

            return Json(new
            {
                accessToken,
                hubUrl = hubUri.ToString().TrimEnd('/')
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        catch (TaskCanceledException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
