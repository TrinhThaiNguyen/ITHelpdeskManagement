
using ITHelpdeshMangament.Models.KnowledgeBase;
using ITHelpdeshMangament.Services.KnowledgeBase;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net;

namespace ITHelpdeshMangament.Controllers;

public class KnowledgeBaseController : Controller
{
    private readonly KnowledgeArticleApiService _knowledgeArticleApiService;

    public KnowledgeBaseController(
        KnowledgeArticleApiService knowledgeArticleApiService)
    {
        _knowledgeArticleApiService = knowledgeArticleApiService;
    }

    private bool IsAuthenticated()
    {
        var token = HttpContext.Session.GetString("AccessToken");
        var expiresAt = HttpContext.Session.GetString("ExpiresAtUtc");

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

        return true;
    }

    private string[] GetRoles()
    {
        return (HttpContext.Session.GetString("Roles") ?? string.Empty)
            .Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);
    }

    private bool IsRequester()
    {
        return GetRoles().Any(role =>
            role.Equals("Requester", StringComparison.OrdinalIgnoreCase));
    }

    private bool IsStaffOrAdmin()
    {
        return GetRoles().Any(role =>
            role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
            role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));
    }

    private bool IsAdmin()
    {
        return GetRoles().Any(role =>
            role.Equals("Admin", StringComparison.OrdinalIgnoreCase));
    }

    private bool IsITStaff()
    {
        return GetRoles().Any(role =>
            role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));
    }

    private Guid? GetCurrentEmployeeId()
    {
        var employeeId = HttpContext.Session.GetString("EmployeeId");

        return Guid.TryParse(employeeId, out var id)
            ? id
            : null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm,
        Guid? categoryId,
        int? status,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsRequester() && !IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var isRequester = IsRequester();

        // Requester cannot choose Draft or Archived articles.
        if (isRequester)
        {
            status = null;
        }

        var filters = new KnowledgeArticleListViewModel
        {
            SearchTerm = searchTerm,
            CategoryId = categoryId,
            Status = status,
            PageNumber = Math.Max(1, pageNumber),
            PageSize = Math.Clamp(pageSize, 5, 50)
        };

        try
        {
            var result = await _knowledgeArticleApiService.GetPagedAsync(
                filters.SearchTerm,
                filters.CategoryId,
                filters.Status,
                filters.PageNumber,
                filters.PageSize,
                cancellationToken);

            result.SearchTerm = filters.SearchTerm;
            result.CategoryId = filters.CategoryId;
            result.Status = filters.Status;

            result.Categories = await _knowledgeArticleApiService.GetCategoriesAsync(
                cancellationToken);

            return View(result);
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
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load knowledge articles. Please try again later.";

            return View(filters);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The knowledge article request timed out.";

            return View(filters);
        }
    }

    [HttpGet]
    public async Task<IActionResult> MyArticles(
    string? searchTerm,
    Guid? categoryId,
    int? status,
    int pageNumber = 1,
    int pageSize = 10,
    CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        var isITStaff = GetRoles().Any(role =>
            role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        if (!isITStaff)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var filters = new KnowledgeArticleListViewModel
        {
            SearchTerm = searchTerm,
            CategoryId = categoryId,
            Status = status,
            PageNumber = Math.Max(1, pageNumber),
            PageSize = Math.Clamp(pageSize, 5, 50)
        };

        try
        {
            var result = await _knowledgeArticleApiService.GetMyArticlesAsync(
                filters.SearchTerm,
                filters.CategoryId,
                filters.Status,
                filters.PageNumber,
                filters.PageSize,
                cancellationToken);

            result.SearchTerm = filters.SearchTerm;
            result.CategoryId = filters.CategoryId;
            result.Status = filters.Status;

            result.Categories = await _knowledgeArticleApiService.GetCategoriesAsync(
                cancellationToken);

            return View("MyArticles", result);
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
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load your articles. Please try again later.";

            return View("MyArticles", filters);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The article request timed out.";

            return View("MyArticles", filters);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsRequester() && !IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var article = await _knowledgeArticleApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (article is null)
            {
                return NotFound();
            }

            var canManageArticle =
                IsAdmin() ||
                (IsITStaff() &&
                 GetCurrentEmployeeId() is Guid employeeId &&
                 article.AuthorId == employeeId);

            ViewBag.CanManageArticle = canManageArticle;

            return View(article);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load article details. Please try again later.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The article request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitFeedback(
        KnowledgeArticleFeedbackViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsRequester())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!ModelState.IsValid || model.ArticleId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Invalid feedback request.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.ArticleId });
        }

        try
        {
            var success = await _knowledgeArticleApiService.SubmitFeedbackAsync(
                model,
                cancellationToken);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] =
                success
                    ? "Thank you for your feedback!"
                    : "Unable to submit your feedback.";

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
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to submit feedback. Please try again.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The feedback request timed out.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id = model.ArticleId });
    }


    [HttpGet]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var model = new CreateKnowledgeArticleViewModel
            {
                Categories = await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken)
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
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load article categories.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The category request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateKnowledgeArticleViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!ModelState.IsValid)
        {
            try
            {
                model.Categories =
                    await _knowledgeArticleApiService.GetCategoriesAsync(
                        cancellationToken);
            }
            catch (Exception ex) when (
                ex is HttpRequestException or
                TaskCanceledException or
                UnauthorizedAccessException)
            {
                TempData["ErrorMessage"] =
                    "Unable to reload article categories.";
            }

            return View(model);
        }

        try
        {
            var articleId = await _knowledgeArticleApiService.CreateAsync(
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Article created successfully as Draft.";

            return RedirectToAction(
                nameof(Details),
                new { id = articleId });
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
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to create article. Please try again.");

            model.Categories =
                await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken);

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");

            model.Categories =
                await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken);

            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var article = await _knowledgeArticleApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (article is null)
            {
                return NotFound();
            }

            // Admin can edit all articles.
            // ITStaff can only edit articles they authored.
            if (!IsAdmin() &&
                (!IsITStaff() ||
                 GetCurrentEmployeeId() is not Guid employeeId ||
                 article.AuthorId != employeeId))
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (article.Status == 3)
            {
                TempData["ErrorMessage"] =
                    "Archived articles cannot be edited.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new CreateKnowledgeArticleViewModel
            {
                Title = article.Title,
                Summary = article.Summary,
                Content = article.Content,
                CategoryId = article.CategoryId,
                Categories = await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken)
            };

            ViewBag.ArticleId = id;

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load article for editing.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        CreateKnowledgeArticleViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (id == Guid.Empty)
        {
            return NotFound();
        }

        try
        {
            var existingArticle =
                await _knowledgeArticleApiService.GetByIdAsync(
                    id,
                    cancellationToken);

            if (existingArticle is null)
            {
                return NotFound();
            }

            // Admin can edit all articles.
            // ITStaff can only edit articles they authored.
            if (!IsAdmin() &&
                (!IsITStaff() ||
                 GetCurrentEmployeeId() is not Guid employeeId ||
                 existingArticle.AuthorId != employeeId))
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (existingArticle.Status == 3)
            {
                TempData["ErrorMessage"] =
                    "Archived articles cannot be edited.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (!ModelState.IsValid)
            {
                model.Categories =
                    await _knowledgeArticleApiService.GetCategoriesAsync(
                        cancellationToken);

                ViewBag.ArticleId = id;
                return View(model);
            }

            var success = await _knowledgeArticleApiService.UpdateAsync(
                        id,
                model,
                cancellationToken);

            if (!success)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Unable to update article.");

                model.Categories =
                    await _knowledgeArticleApiService.GetCategoriesAsync(
                        cancellationToken);

                ViewBag.ArticleId = id;
                return View(model);
            }

            TempData["SuccessMessage"] =
                "Article updated successfully.";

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
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to update article. Please try again.");

            model.Categories =
                await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken);

            ViewBag.ArticleId = id;
            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out.");

            model.Categories =
                await _knowledgeArticleApiService.GetCategoriesAsync(
                    cancellationToken);

            ViewBag.ArticleId = id;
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
        if (!IsAuthenticated())
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsStaffOrAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (id == Guid.Empty ||
            status is < 1 or > 3)
        {
            return BadRequest();
        }
        try
        {
            var article =
                await _knowledgeArticleApiService.GetByIdAsync(
                    id,
                    cancellationToken);

            if (article is null)
            {
                return NotFound();
            }

            // Admin can change all articles.
            // ITStaff can only change articles they authored.
            if (!IsAdmin() &&
                (!IsITStaff() ||
                 GetCurrentEmployeeId() is not Guid employeeId ||
                 article.AuthorId != employeeId))
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            if (article.Status == 3)
            {
                TempData["ErrorMessage"] =
                    "Archived articles cannot be changed.";

                return RedirectToAction(nameof(Details), new { id });
            }

            var success = await _knowledgeArticleApiService.ChangeStatusAsync(
                id,
                status,
                cancellationToken);

            TempData[success ? "SuccessMessage" : "ErrorMessage"] =
                success
                    ? status switch
                    {
                        1 => "Article saved as Draft.",
                        2 => "Article published successfully.",
                        3 => "Article archived successfully.",
                        _ => "Article status updated."
                    }
                    : "Unable to change article status.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to change article status. Please try again.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The request timed out.";

            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // GET: /KnowledgeBase/Analytics
    public async Task<IActionResult> Analytics(
        CancellationToken cancellationToken = default)
    {
        if (!IsAuthenticated())
            return RedirectToAction("Login", "Account");

        if (!IsStaffOrAdmin())
            return StatusCode(StatusCodes.Status403Forbidden);

        try
        {
            var result = await _knowledgeArticleApiService.GetAnalyticsAsync(
                cancellationToken);

            return View(result);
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
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load Knowledge Base analytics. Please try again.";

            return View(new KnowledgeBaseAnalyticsViewModel());
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The request timed out while loading analytics.";

            return View(new KnowledgeBaseAnalyticsViewModel());
        }
    }
}
