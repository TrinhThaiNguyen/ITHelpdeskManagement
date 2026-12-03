
using System.Net;
using ITHelpdeshMangament.Models.Users;
using ITHelpdeshMangament.Services.Users;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class UsersController : Controller
{
    private readonly UserManagementApiService _userService;

    public UsersController(UserManagementApiService userService)
    {
        _userService = userService;
    }

    private bool IsAuthenticated()
    {
        var token = HttpContext.Session.GetString("AccessToken");
        var expiresAt = HttpContext.Session.GetString("ExpiresAtUtc");

        if (string.IsNullOrWhiteSpace(token) ||
            !DateTime.TryParse(
                expiresAt,
                null,
                System.Globalization.DateTimeStyles.RoundtripKind,
                out var expiration) ||
            expiration <= DateTime.UtcNow)
        {
            HttpContext.Session.Clear();
            return false;
        }

        return true;
    }

    private bool IsAdmin()
    {
        var roles = HttpContext.Session.GetString("Roles");

        return !string.IsNullOrWhiteSpace(roles) &&
            roles.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries)
            .Any(role => role.Trim().Equals(
                "Admin",
                StringComparison.OrdinalIgnoreCase));
    }

    private IActionResult? CheckAccess()
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        return null;
    }

    public async Task<IActionResult> Index(
        string? searchTerm,
        string? role,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult != null)
            return accessResult;

        try
        {
            var model = await _userService.GetUsersAsync(
                searchTerm,
                role,
                pageNumber,
                pageSize,
                cancellationToken);

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] =
                $"Unable to load users: {ex.Message}";

            return View(new UserListViewModel
            {
                SearchTerm = searchTerm,
                RoleFilter = role,
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }
    }

    public async Task<IActionResult> Details(
        Guid id,
        int historyPage = 1,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult != null)
            return accessResult;

        try
        {
            var user = await _userService.GetUserByIdAsync(
                id,
                cancellationToken);

            if (user == null)
                return NotFound();

            var history = await _userService.GetUserRoleHistoryAsync(
                id,
                historyPage,
                10,
                cancellationToken);

            var model = new UserDetailsViewModel
            {
                User = user,
                RoleHistory = history
            };

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] =
                $"Unable to load user details: {ex.Message}";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(
        Guid id,
        UpdateUserRoleViewModel model,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult != null)
            return accessResult;

        if (id == Guid.Empty)
            return BadRequest();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] =
                "Invalid role update information.";

            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _userService.UpdateUserRoleAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "User role updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] =
                $"Unable to update user role: {ex.Message}";

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
