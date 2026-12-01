
using ITHelpdeshMangament.Models.Tickets;
using ITHelpdeshMangament.Services.Tickets;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net;

namespace ITHelpdeshMangament.Controllers;

public class TicketReopenRequestsController : Controller
{
    private readonly TicketReopenRequestApiService _reopenRequestApiService;

    public TicketReopenRequestsController(
        TicketReopenRequestApiService reopenRequestApiService)
    {
        _reopenRequestApiService = reopenRequestApiService;
    }

    private bool IsAuthorized()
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
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int pageNumber = 1,
        int pageSize = 10,
        string? searchTerm = null,
        int? status = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 5, 50);

        if (status.HasValue && status.Value is < 1 or > 3)
        {
            status = null;
        }

        var filters = new TicketReopenRequestListViewModel
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SearchTerm = searchTerm?.Trim(),
            Status = status,
            SortBy = "createdAt",
            SortDescending = true
        };

        try
        {
            var model = await _reopenRequestApiService.GetPagedAsync(
                filters,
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
                "Unable to load reopen requests. Please try again.";

            return View(filters);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The reopen request service timed out.";

            return View(filters);
        }
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(
        Guid id,
        ReviewTicketReopenRequestViewModel model,
        int pageNumber = 1,
        int pageSize = 10,
        string? searchTerm = null,
        int? status = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        model.RequestId = id;

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] =
                "Please select Approve or Reject.";

            return RedirectToAction(nameof(Index), new
            {
                pageNumber,
                pageSize,
                searchTerm,
                status
            });
        }

        if (model.IsApproved == false &&
            string.IsNullOrWhiteSpace(model.ReviewReason))
        {
            TempData["ErrorMessage"] =
                "A review reason is required when rejecting a request.";

            return RedirectToAction(nameof(Index), new
            {
                pageNumber,
                pageSize,
                searchTerm,
                status
            });
        }

        try
        {
            await _reopenRequestApiService.ReviewAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] = model.IsApproved == true
                ? "Reopen request approved successfully."
                : "Reopen request rejected successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (ArgumentException)
        {
            TempData["ErrorMessage"] =
                "Please select a valid review decision.";
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to review this request. It may already have been reviewed.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The review service timed out.";
        }

        return RedirectToAction(nameof(Index), new
        {
            pageNumber,
            pageSize,
            searchTerm,
            status
        });
    }

}
