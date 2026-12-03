using System.Globalization;
using System.Net;
using ITHelpdeshMangament.Models.Employees;
using ITHelpdeshMangament.Services.Employees;
using ITHelpdeshMangament.Services.Departments;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class EmployeesController : Controller
{
    private readonly EmployeeApiService _employeeApiService;
    private readonly DepartmentApiService _departmentApiService;

    public EmployeesController(
        EmployeeApiService employeeApiService,
        DepartmentApiService departmentApiService)
    {
        _employeeApiService = employeeApiService;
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
                DateTimeStyles.RoundtripKind,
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
        {
            return RedirectToAction("Login", "Account");
        }

        if (!IsAdmin())
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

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

        var model = new EmployeeListViewModel
        {
            SearchTerm = searchTerm,
            StatusFilter = statusFilter
        };

        try
        {
            var employees = await _employeeApiService.GetAllAsync(
                cancellationToken);

            var filteredEmployees = employees.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var keyword = searchTerm.Trim();

                filteredEmployees = filteredEmployees.Where(employee =>
                    employee.FullName.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase) ||
                    employee.Email.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase) ||
                    (employee.PhoneNumber?.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase) ?? false) ||
                    employee.DepartmentName.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase));
            }

            filteredEmployees = statusFilter?.ToLowerInvariant() switch
            {
                "active" => filteredEmployees.Where(e => e.IsActive),
                "inactive" => filteredEmployees.Where(e => !e.IsActive),
                _ => filteredEmployees
            };

            model.Employees = filteredEmployees
                .OrderBy(employee => employee.FullName)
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
                "Unable to load employees. Please try again later.";

            return View(model);
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The employee request timed out.";

            return View(model);
        }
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
            var employee = await _employeeApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (employee is null)
                return NotFound();

            return View(employee);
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
                "Unable to load employee details. Please try again later.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The employee request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }


    [HttpGet]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        try
        {
            var model = new EmployeeFormViewModel
            {
                Departments = await _departmentApiService.GetActiveAsync(
                    cancellationToken)
            };

            if (model.Departments.Count == 0)
            {
                TempData["ErrorMessage"] =
                    "No active departments available. Please create or activate a department first.";

                return RedirectToAction(nameof(Index));
            }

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

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The department request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        EmployeeFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (!ModelState.IsValid)
        {
            try
            {
                model.Departments =
                    await _departmentApiService.GetActiveAsync(
                        cancellationToken);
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
                    "Unable to reload departments.";
            }
            catch (TaskCanceledException)
            {
                TempData["ErrorMessage"] =
                    "The department request timed out.";
            }

            return View(model);
        }

        try
        {
            var employeeId = await _employeeApiService.CreateAsync(
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Employee created successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = employeeId });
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
            when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(
                string.Empty,
                "The employee information was rejected by the API.");

            model.Departments =
                await _departmentApiService.GetActiveAsync(
                    cancellationToken);

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to create employee. Please try again.");

            model.Departments =
                await _departmentApiService.GetActiveAsync(
                    cancellationToken);

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");

            model.Departments =
                await _departmentApiService.GetActiveAsync(
                    cancellationToken);

            return View(model);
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
            var employee = await _employeeApiService.GetByIdAsync(
                id,
                cancellationToken);

            if (employee is null)
                return NotFound();

            var model = new EmployeeFormViewModel
            {
                Id = employee.Id,
                FullName = employee.FullName,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                DepartmentId = employee.DepartmentId,
                Departments = await _departmentApiService.GetActiveAsync(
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
                "Unable to load employee information.";

            return RedirectToAction(nameof(Index));
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The employee request timed out.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        EmployeeFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var accessResult = CheckAccess();

        if (accessResult is not null)
            return accessResult;

        if (id == Guid.Empty)
            return NotFound();

        model.Id = id;

        if (model.DepartmentId == Guid.Empty)
        {
            ModelState.AddModelError(
                nameof(model.DepartmentId),
                "Please select a department.");
        }

        if (!ModelState.IsValid)
        {
            try
            {
                model.Departments =
                    await _departmentApiService.GetActiveAsync(
                        cancellationToken);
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
                    "Unable to reload departments.";
            }
            catch (TaskCanceledException)
            {
                TempData["ErrorMessage"] =
                    "The department request timed out.";
            }

            return View(model);
        }

        try
        {
            await _employeeApiService.UpdateAsync(
                id,
                model,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Employee updated successfully.";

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
            ModelState.AddModelError(
                string.Empty,
                "Unable to update employee. Please try again.");

            model.Departments =
                await _departmentApiService.GetActiveAsync(
                    cancellationToken);

            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The request timed out. Please try again.");

            model.Departments =
                await _departmentApiService.GetActiveAsync(
                    cancellationToken);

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
            await _employeeApiService.DeactivateAsync(
                id,
                cancellationToken);

            TempData["SuccessMessage"] =
                "Employee deactivated successfully.";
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
                "Unable to deactivate employee. Please try again.";
        }
        catch (TaskCanceledException)
        {
            TempData["ErrorMessage"] =
                "The request timed out. Please try again.";
        }

        return RedirectToAction(nameof(Index));
    }


}
