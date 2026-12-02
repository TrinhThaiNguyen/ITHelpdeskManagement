
using ITHelpdeshMangament.Models.Tickets;
using ITHelpdeshMangament.Services.KnowledgeBase;
using ITHelpdeshMangament.Services.Tickets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
using System.Net;

namespace ITHelpdeshMangament.Controllers;

public class TicketsController : Controller
{
    private readonly TicketApiService _ticketApiService;
    private readonly TicketReopenRequestApiService _ticketReopenRequestApiService;
    private readonly KnowledgeArticleApiService _knowledgeArticleApiService;

    public TicketsController(
        TicketApiService ticketApiService,
        TicketReopenRequestApiService ticketReopenRequestApiService,
        KnowledgeArticleApiService knowledgeArticleApiService)
    {
        _ticketApiService = ticketApiService;
        _ticketReopenRequestApiService = ticketReopenRequestApiService;
        _knowledgeArticleApiService = knowledgeArticleApiService;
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

        var isAuthorized = (roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        return isAuthorized;
    }

    private bool IsCreateAuthorized()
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
    public async Task<IActionResult> RelatedKnowledgeArticles(
    [FromQuery] string keyword,
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(keyword))
            return Json(Array.Empty<object>());

        try
        {
            var articles = await _knowledgeArticleApiService.GetRelatedAsync(
                keyword,
                5,
                cancellationToken);

            var result = articles.Select(article => new
            {
                article.Id,
                article.Title,
                article.Summary,
                article.CategoryName
            });

            return Json(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { message = "Knowledge Base is temporarily unavailable." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Create(
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var canSelectRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        var model = new CreateTicketViewModel
        {
            Priority = 2,
            CanSelectRequester = canSelectRequester
        };

        try
        {
            await LoadCreateDropdownsAsync(model, cancellationToken);
            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to load ticket creation data. Please refresh and try again.";
            return View(model);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The ticket service request timed out. Please try again.";
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateTicketViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var canSelectRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        model.CanSelectRequester = canSelectRequester;

        if (canSelectRequester &&
            (!model.RequesterId.HasValue ||
             model.RequesterId.Value == Guid.Empty))
        {
            ModelState.AddModelError(
                nameof(model.RequesterId),
                "Please select a requester.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCreateDropdownsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            var ticketId = await _ticketApiService.CreateTicketAsync(
                model,
                canSelectRequester,
                cancellationToken);

            TempData["SuccessMessage"] = "Ticket created successfully.";

            if (canSelectRequester)
            {
                return RedirectToAction(nameof(Details), new { id = ticketId });
            }

            return RedirectToAction(
                nameof(CreateConfirmation),
                new { id = ticketId });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to create ticket. Please check the information and try again.";
            await LoadCreateDropdownsAsync(model, cancellationToken);
            return View(model);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The ticket creation request timed out.";
            await LoadCreateDropdownsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult CreateConfirmation(Guid id)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        return View(id);
    }

    public async Task<IActionResult> Index(
        string? searchTerm,
        int? status,
        int? priority,
        Guid? departmentId,
        Guid? assigneeId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var filters = new TicketListViewModel
        {
            SearchTerm = searchTerm,
            Status = status,
            Priority = priority,
            DepartmentId = departmentId,
            AssigneeId = assigneeId,
            PageNumber = Math.Max(1, pageNumber),
            PageSize = Math.Clamp(pageSize, 5, 50)
        };

        ViewBag.Departments = new List<SelectListItem>();
        ViewBag.Assignees = new List<TicketAssigneeViewModel>();

        try
        {
            ViewBag.Departments = await _ticketApiService.GetDepartmentsAsync(
                cancellationToken);

            ViewBag.Assignees = await _ticketApiService.GetActiveITStaffAsync(
                cancellationToken);

            var result = await _ticketApiService.GetTicketsAsync(
                filters,
                cancellationToken);

            return View(result);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to connect to the ticket service. Please try again later.";

            return View(filters);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket service request timed out.";

            return View(filters);
        }
    }

    [HttpGet]
    public async Task<IActionResult> MyTickets(
        string? searchTerm,
        int? status,
        int? priority,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        var filters = new TicketListViewModel
        {
            SearchTerm = searchTerm,
            Status = status,
            Priority = priority,
            PageNumber = Math.Max(1, pageNumber),
            PageSize = Math.Clamp(pageSize, 5, 50)
        };

        try
        {
            var result = await _ticketApiService.GetTicketsAsync(
                filters,
                cancellationToken);

            return View(result);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load your tickets. Please try again later.";

            return View(filters);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket service request timed out.";

            return View(filters);
        }
    }


    public async Task<IActionResult> Details(
        Guid id,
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

        try
        {
            var ticket = await _ticketApiService.GetTicketByIdAsync(
                id,
                cancellationToken);

            if (ticket is null)
            {
                return NotFound();
            }

            ticket.Comments = await _ticketApiService.GetTicketCommentsAsync(
                id,
                cancellationToken);

            ticket.Histories = await _ticketApiService.GetTicketHistoryAsync(
                id,
                cancellationToken);
            ticket.Attachments = await _ticketApiService.GetTicketAttachmentsAsync(
                id,
                cancellationToken);
            var assignment = await _ticketApiService.GetAssignmentAsync(
                id,
                cancellationToken);

            ticket.AssigneeId = assignment?.AssigneeId;
            ticket.AssigneeName = assignment?.AssigneeName;
            ticket.AssigneeEmail = assignment?.AssigneeEmail;
            ticket.AssignedAt = assignment?.AssignedAt;

            ticket.AvailableAssignees = await _ticketApiService.GetActiveITStaffAsync(
                cancellationToken);

            // Resolve assignee IDs to display names in activity history.
            foreach (var history in ticket.Histories)
            {
                history.OldValueDisplay = Guid.TryParse(history.OldValue, out var oldId)
                    ? ticket.AvailableAssignees.FirstOrDefault(x => x.Id == oldId)?.FullName
                        ?? history.OldValue
                    : history.OldValue;

                history.NewValueDisplay = Guid.TryParse(history.NewValue, out var newId)
                    ? ticket.AvailableAssignees.FirstOrDefault(x => x.Id == newId)?.FullName
                        ?? history.NewValue
                    : history.NewValue;
            }

            return View(ticket);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load ticket details. Please try again later.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket service request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReopenRequest(
    Guid id,
    CreateTicketReopenRequestViewModel model,
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] =
                "Please enter a reason between 10 and 1000 characters.";

            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }

        try
        {
            model.TicketId = id;

            await _ticketReopenRequestApiService.CreateAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Your reopen request has been submitted successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to submit the reopen request. " +
                "Please check the ticket status or existing pending request.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The reopen request service timed out.";
        }

        return RedirectToAction(nameof(MyTicketDetails), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> MyTicketDetails(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var ticket = await _ticketApiService.GetTicketByIdAsync(
                id,
                cancellationToken);

            if (ticket is null)
            {
                return NotFound();
            }

            ticket.Comments = await _ticketApiService.GetTicketCommentsAsync(
                id, cancellationToken);

            ticket.Histories = await _ticketApiService.GetTicketHistoryAsync(
                id, cancellationToken);

            ticket.Attachments = await _ticketApiService.GetTicketAttachmentsAsync(
                id, cancellationToken);

            var reopenRequests = await _ticketReopenRequestApiService.GetByTicketIdAsync(
                id, cancellationToken);

            ticket.ReopenRequest = reopenRequests
                .OrderByDescending(request => request.CreatedAt)
                .FirstOrDefault();

            return View(ticket);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load ticket details. Please try again later.";

            return RedirectToAction(nameof(MyTickets));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket service request timed out.";

            return RedirectToAction(nameof(MyTickets));
        }
    }

    [HttpGet]
    public async Task<IActionResult> MyTicketAttachmentDownload(
    Guid id,
    Guid attachmentId,
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;
        var isRequester = roles.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role => role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        if (id == Guid.Empty || attachmentId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var file = await _ticketApiService.DownloadTicketAttachmentAsync(
                id,
                attachmentId,
                cancellationToken);

            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to download the attachment. Please try again later.";
            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The attachment download request timed out.";
            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> TicketAttachmentDownload(
    Guid id,
    Guid attachmentId,
    CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (id == Guid.Empty || attachmentId == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var file = await _ticketApiService.DownloadTicketAttachmentAsync(
                id,
                attachmentId,
                cancellationToken);

            return File(file.Content, file.ContentType, file.FileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to download the attachment. Please try again later.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The attachment download request timed out.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> MyTicketAttachmentUpload(
    Guid id,
    IFormFile? file,
    CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        if (file == null || file.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a file.";
            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }

        try
        {
            await _ticketApiService.UploadTicketAttachmentAsync(
                id,
                file,
                cancellationToken);

            TempData["SuccessMessage"] = "Attachment uploaded successfully.";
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
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to upload the attachment. Please try again later.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The attachment upload request timed out.";
        }

        return RedirectToAction(nameof(MyTicketDetails), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> TicketAttachmentUpload(
    Guid id,
    IFormFile? file,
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

        if (file == null || file.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a file.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _ticketApiService.UploadTicketAttachmentAsync(
                id,
                file,
                cancellationToken);

            TempData["SuccessMessage"] = "Attachment uploaded successfully.";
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
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to upload the attachment. Please try again later.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The attachment upload request timed out.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MyTicketDetailsComment(
        Guid id,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (!IsCreateAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = HttpContext.Session.GetString("Roles") ?? string.Empty;

        var isRequester = roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

        if (!isRequester)
        {
            return Forbid();
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["ErrorMessage"] = "Comment content is required.";
            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }

        if (content.Length > 4000)
        {
            TempData["ErrorMessage"] = "Comment cannot exceed 4000 characters.";
            return RedirectToAction(nameof(MyTicketDetails), new { id });
        }

        try
        {
            await _ticketApiService.AddTicketCommentAsync(
                id,
                content,
                isInternal: false,
                cancellationToken);

            TempData["SuccessMessage"] = "Your comment has been sent.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to send your comment. Please try again.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The comment service request timed out.";
        }

        return RedirectToAction(nameof(MyTicketDetails), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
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

        try
        {
            var ticket = await _ticketApiService.GetTicketByIdAsync(
              id,
              cancellationToken);

            if (ticket is null)
            {
                return NotFound();
            }

            if (ticket.Status is 5 or 6)
            {
                TempData["ErrorMessage"] =
                    "Resolved or closed tickets cannot be Edited. Please reopen the ticket first.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new EditTicketViewModel
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Description = ticket.Description,
                Priority = ticket.Priority,
                CategoryId = ticket.CategoryId,
                DepartmentId = ticket.DepartmentId
            };

            await LoadEditDropdownsAsync(model, cancellationToken);

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load ticket for editing.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket service request timed out.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        EditTicketViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (model.Id == Guid.Empty)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await LoadEditDropdownsAsync(model, cancellationToken);
            return View(model);
        }

        try
        {
            await _ticketApiService.UpdateTicketAsync(
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Ticket updated successfully.";

            return RedirectToAction(nameof(Details), new { id = model.Id });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;

            await LoadEditDropdownsAsync(model, cancellationToken);
            return View(model);
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to update ticket. Please try again.";

            await LoadEditDropdownsAsync(model, cancellationToken);
            return View(model);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The ticket update request timed out.";

            await LoadEditDropdownsAsync(model, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        int status,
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

        try
        {
            await _ticketApiService.UpdateTicketStatusAsync(
                id,
                status,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Ticket status updated successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to change ticket status. The requested transition may not be allowed.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The status update request timed out.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadEditDropdownsAsync(
        EditTicketViewModel model,
        CancellationToken cancellationToken)
    {
        model.Categories = await _ticketApiService.GetCategoriesAsync(
            cancellationToken);

        model.Departments = await _ticketApiService.GetDepartmentsAsync(
            cancellationToken);
    }

    private async Task LoadCreateDropdownsAsync(
        CreateTicketViewModel model,
        CancellationToken cancellationToken)
    {
        model.Categories = await _ticketApiService.GetCategoriesAsync(
            cancellationToken);

        model.Departments = await _ticketApiService.GetDepartmentsAsync(
            cancellationToken);

        if (model.CanSelectRequester)
        {
            model.Employees = await _ticketApiService.GetActiveEmployeesAsync(
                cancellationToken);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(
        Guid id,
        string content,
        bool isInternal = false,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var roles = (HttpContext.Session.GetString("Roles") ?? string.Empty)
    .Split(
        ',',
        StringSplitOptions.RemoveEmptyEntries |
        StringSplitOptions.TrimEntries);

        var canCreateInternalComment = roles.Any(role =>
            role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
            role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        if (isInternal && !canCreateInternalComment)
        {
            return Forbid();
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            TempData["ErrorMessage"] = "Comment content is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _ticketApiService.AddTicketCommentAsync(
                id,
                content,
                isInternal,
                cancellationToken);

            TempData["SuccessMessage"] = "Comment added successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to add comment. Please try again later.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The comment request timed out.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
    Guid id,
    AssignTicketRequestViewModel model,
    CancellationToken cancellationToken = default)
    {
        if (!IsAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (id == Guid.Empty || model.AssigneeId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Please select a valid IT Staff member.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            await _ticketApiService.AssignTicketAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] = "Ticket assigned successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to assign ticket.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The assignment request timed out.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unassign(
        Guid id,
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

        try
        {
            await _ticketApiService.UnassignTicketAsync(
                id,
                cancellationToken);

            TempData["SuccessMessage"] = "Ticket unassigned successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to unassign ticket.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The unassignment request timed out.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
