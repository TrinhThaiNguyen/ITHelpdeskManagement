
using System.Net;
using ITHelpdeshMangament.Models.Departments;
using ITHelpdeshMangament.Services.Departments;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class DepartmentsController : Controller
{
    private readonly DepartmentApiService _departmentApiService;

    public DepartmentsController(
        DepartmentApiService departmentApiService)
    {
        _departmentApiService = departmentApiService;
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
        var roles = (HttpContext.Session.GetString("Roles") ?? string.Empty)
            .Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

        return roles.Any(role =>
            role.Equals("Admin", StringComparison.OrdinalIgnoreCase));
    }

    private IActionResult? CheckAccess()
    {
        if (!IsAuthenticated())
            return RedirectToAction("Login", "Account");

        if (!IsAdmin())
            return StatusCode(StatusCodes.Status403Forbidden);

        return null;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm,
        string? statusFilter,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        var model = new DepartmentListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter
        };

        try
        {
            var departments = await _departmentApiService.GetAllAsync(
                cancellationToken);

            var filteredDepartments = departments.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var keyword = searchTerm.Trim();

                filteredDepartments = filteredDepartments.Where(department =>
                    department.Name.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase) ||
                    (department.Description?.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase) ?? false));
            }

            filteredDepartments = statusFilter?.ToLowerInvariant() switch
            {
                "active" => filteredDepartments.Where(d => d.IsActive),
                "inactive" => filteredDepartments.Where(d => !d.IsActive),
                _ => filteredDepartments
            };

            model.Departments = filteredDepartments
                .OrderBy(department => department.Name)
                .ToList();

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
                "Unable to load departments. Please try again later.";

            return View(model);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The department request timed out.";

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (id == Guid.Empty)
            return NotFound();

        try
        {
            await _departmentApiService.DeactivateAsync(
                id,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Department deactivated successfully.";
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Conflict)
        {
            TempData["ErrorMessage"] =
                "This department cannot be deactivated because it still has associated employees or other dependencies.";
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to deactivate department. Please try again.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The department request timed out.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (id == Guid.Empty)
            return NotFound();

        try
        {
            var department = await _departmentApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (department is null)
                return NotFound();

            return View(department);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to load department details.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The department request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (id == Guid.Empty)
            return NotFound();

        try
        {
            var department = await _departmentApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (department is null)
                return NotFound();

            var model = new DepartmentFormViewModel
            {
                Id = department.Id,
                Name = department.Name,
                Description = department.Description
            };

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to load department.";
            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] = "The department request timed out.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        DepartmentFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (id == Guid.Empty || (model.Id.HasValue && model.Id.Value != id))
            return NotFound();

        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        try
        {
            await _departmentApiService.UpdateAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] = "Department updated successfully.";

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to update department. Please try again.");

            model.Id = id;
            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The department request timed out.");

            model.Id = id;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        return View(new DepartmentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DepartmentFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _departmentApiService.CreateAsync(
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Department created successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode == HttpStatusCode.Forbidden)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to create department. Please check the department information and try again.");

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The department request timed out.");

            return View(model);
        }
    }
}
