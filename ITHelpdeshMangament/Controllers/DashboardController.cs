
using ITHelpdeshMangament.Models.Dashboard;
using ITHelpdeshMangament.Services.Dashboard;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class DashboardController : Controller
{
    private readonly DashboardApiService _dashboardApiService;

    public DashboardController(
        DashboardApiService dashboardApiService)
    {
        _dashboardApiService = dashboardApiService;
    }

    private bool IsDashboardAuthorized()
    {
        var token = HttpContext.Session.GetString("AccessToken");
        var expiresAt = HttpContext.Session.GetString("ExpiresAtUtc");
        var roles = HttpContext.Session.GetString("Roles");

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

        var isAuthorized = (roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase));

        if (!isAuthorized)
        {
            HttpContext.Session.Clear();
            return false;
        }

        return true;
    }


    private async Task<T> GetDashboardDataAsync<T>(
        Task<T> apiTask,
        T fallback,
        string dataName,
        ConcurrentBag<string> failedSections)
    {
        try
        {
            return await apiTask;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (OperationCanceledException)
            when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            failedSections.Add(dataName);
            return fallback;
        }
    }


    [HttpGet]
    public async Task<IActionResult> Index(
        string? range,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        if (!IsDashboardAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        range = string.IsNullOrWhiteSpace(range)
            ? "Last30Days"
            : range;

        DateOnly selectedFromDate;
        DateOnly selectedToDate;

        switch (range)
        {
            case "Today":
                selectedFromDate = today;
                selectedToDate = today;
                break;

            case "Last7Days":
                selectedFromDate = today.AddDays(-6);
                selectedToDate = today;
                break;

            case "Last30Days":
                selectedFromDate = today.AddDays(-29);
                selectedToDate = today;
                break;

            case "Custom":
                if (!fromDate.HasValue ||
                    !toDate.HasValue ||
                    fromDate.Value > toDate.Value ||
                    toDate.Value.DayNumber - fromDate.Value.DayNumber > 365)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Please select a valid date range within 366 days.");

                    selectedFromDate = today.AddDays(-29);
                    selectedToDate = today;
                    range = "Last30Days";
                }
                else
                {
                    selectedFromDate = fromDate.Value;
                    selectedToDate = toDate.Value;
                }
                break;

            default:
                range = "Last30Days";
                selectedFromDate = today.AddDays(-29);
                selectedToDate = today;
                break;
        }

        try
        {
            // Existing dashboard data
            var summaryTask = _dashboardApiService.GetSummaryAsync(
                cancellationToken);

            var slaSummaryTask = _dashboardApiService.GetSlaSummaryAsync(
                cancellationToken);

            var priorityTask = _dashboardApiService.GetByPriorityAsync(
                cancellationToken);

            var departmentsTask = _dashboardApiService.GetByDepartmentAsync(
                cancellationToken);

            var trendsTask = _dashboardApiService.GetTrendsAsync(
                selectedFromDate,
                selectedToDate,
                cancellationToken);

            var statusDistributionTask =
                _dashboardApiService.GetTicketStatusDistributionAsync(
                    cancellationToken);

            // Reopen request analytics
            var reopenSummaryTask =
                _dashboardApiService.GetReopenRequestSummaryAsync(
                    cancellationToken);

            var reopenTrendsTask =
                _dashboardApiService.GetReopenRequestTrendsAsync(
                    selectedFromDate,
                    selectedToDate,
                    cancellationToken);

            // SLA analytics
            var slaPriorityTask =
                _dashboardApiService.GetSlaPriorityStatisticsAsync(
                    cancellationToken);

            var slaTrendsTask =
                _dashboardApiService.GetSlaBreachTrendsAsync(
                    selectedFromDate,
                    selectedToDate,
                    cancellationToken);

            // Ticket analytics
            var ticketAgingTask =
                _dashboardApiService.GetTicketAgingAsync(
                    cancellationToken);

            var unassignedTicketsTask =
                _dashboardApiService.GetUnassignedTicketsAsync(
                    cancellationToken);

            var overdueTicketsTask =
                _dashboardApiService.GetOverdueTicketsAsync(
                    cancellationToken);

            // Staff and department analytics
            var staffWorkloadTask =
                _dashboardApiService.GetStaffWorkloadAsync(
                    cancellationToken);

            var staffPerformanceTask =
                _dashboardApiService.GetStaffPerformanceAsync(
                    cancellationToken);

            var departmentPerformanceTask =
                _dashboardApiService.GetDepartmentPerformanceAsync(
                    cancellationToken);

            // Wait for all API requests to complete
            var failedSections = new ConcurrentBag<string>();

            var summaryResultTask = GetDashboardDataAsync(
                summaryTask, null, "Ticket Summary", failedSections);

            var slaSummaryResultTask = GetDashboardDataAsync(
                slaSummaryTask, null, "SLA Summary", failedSections);

            var priorityResultTask = GetDashboardDataAsync(
                priorityTask, new(), "Priority Statistics", failedSections);

            var departmentsResultTask = GetDashboardDataAsync(
                departmentsTask, new(), "Department Statistics", failedSections);

            var trendsResultTask = GetDashboardDataAsync(
                trendsTask, new(), "Ticket Trends", failedSections);

            var statusDistributionResultTask = GetDashboardDataAsync(
                statusDistributionTask, new(), "Ticket Status Distribution", failedSections);

            var reopenSummaryResultTask = GetDashboardDataAsync(
                reopenSummaryTask, new(), "Reopen Request Summary", failedSections);

            var reopenTrendsResultTask = GetDashboardDataAsync(
                reopenTrendsTask, new(), "Reopen Request Trends", failedSections);

            var slaPriorityResultTask = GetDashboardDataAsync(
                slaPriorityTask, new(), "SLA Priority Statistics", failedSections);

            var slaTrendsResultTask = GetDashboardDataAsync(
                slaTrendsTask, new(), "SLA Trends", failedSections);

            var ticketAgingResultTask = GetDashboardDataAsync(
                ticketAgingTask, new(), "Ticket Aging", failedSections);

            var unassignedTicketsResultTask = GetDashboardDataAsync(
                unassignedTicketsTask, new(), "Unassigned Tickets", failedSections);

            var overdueTicketsResultTask = GetDashboardDataAsync(
                overdueTicketsTask, new(), "Overdue Tickets", failedSections);

            var staffWorkloadResultTask = GetDashboardDataAsync(
                staffWorkloadTask, new(), "Staff Workload", failedSections);

            var staffPerformanceResultTask = GetDashboardDataAsync(
                staffPerformanceTask, new(), "Staff Performance", failedSections);

            var departmentPerformanceResultTask = GetDashboardDataAsync(
                departmentPerformanceTask, new(), "Department Performance", failedSections);

            await Task.WhenAll(
                summaryResultTask,
                slaSummaryResultTask,
                priorityResultTask,
                departmentsResultTask,
                trendsResultTask,
                statusDistributionResultTask,
                reopenSummaryResultTask,
                reopenTrendsResultTask,
                slaPriorityResultTask,
                slaTrendsResultTask,
                ticketAgingResultTask,
                unassignedTicketsResultTask,
                overdueTicketsResultTask,
                staffWorkloadResultTask,
                staffPerformanceResultTask,
                departmentPerformanceResultTask);

            // Retrieve API results safely
            var summary = await summaryResultTask;
            var slaSummary = await slaSummaryResultTask;
            var priority = await priorityResultTask;
            var departments = await departmentsResultTask;
            var trends = await trendsResultTask;
            var statusDistribution = await statusDistributionResultTask;

            var reopenSummary = await reopenSummaryResultTask;
            var reopenTrends = await reopenTrendsResultTask;

            var slaPriority = await slaPriorityResultTask;
            var slaTrends = await slaTrendsResultTask;

            var ticketAging = await ticketAgingResultTask;
            var unassignedTickets = await unassignedTicketsResultTask;
            var overdueTickets = await overdueTicketsResultTask;

            var staffWorkload = await staffWorkloadResultTask;
            var staffPerformance = await staffPerformanceResultTask;
            var departmentPerformance = await departmentPerformanceResultTask;

            // Report partial loading failures
            if (failedSections.Count > 0)
            {
                ViewBag.ErrorMessage =
                    "Some dashboard sections could not be loaded: " +
                    string.Join(", ", failedSections) +
                    ". Please try again later.";
            }


            var model = new DashboardViewModel
            {
                // Ticket summary
                TotalTickets = summary?.TotalTickets ?? 0,
                NewTickets = summary?.NewTickets ?? 0,
                InProgressTickets = summary?.InProgressTickets ?? 0,
                ResolvedTickets = summary?.ResolvedTickets ?? 0,
                ClosedTickets = summary?.ClosedTickets ?? 0,

                // SLA summary
                TotalTicketsWithSla = slaSummary?.TotalTicketsWithSla ?? 0,
                ResponseOverdueCount = slaSummary?.ResponseBreachedCount ?? 0,
                ResolutionOverdueCount = slaSummary?.ResolutionBreachedCount ?? 0,

                // Existing chart data
                PriorityStatistics = priority,
                DepartmentStatistics = departments,
                TicketTrends = trends,
                StatusDistribution = statusDistribution,

                // Reopen request analytics
                ReopenRequestSummary = reopenSummary,
                ReopenRequestTrends = reopenTrends,

                // SLA analytics
                SlaPerformance = slaSummary ?? new(),
                SlaPriorityStatistics = slaPriority,
                SlaBreachTrends = slaTrends,

                // Ticket analytics
                TicketAging = ticketAging,
                UnassignedTickets = unassignedTickets,
                OverdueTickets = overdueTickets,

                // Staff and department analytics
                StaffWorkload = staffWorkload,
                StaffPerformance = staffPerformance,
                DepartmentPerformance = departmentPerformance,

                // Dashboard date filter
                FromDate = selectedFromDate,
                ToDate = selectedToDate,
                Range = range,
            };

            return View(model);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }

        catch (HttpRequestException)
        {
            ViewBag.ErrorMessage =
                "Unable to connect to the Backend API. Please check whether the API is running.";

            return View(new DashboardViewModel());
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ViewBag.ErrorMessage =
                "The Backend API request timed out. Please try again.";

            return View(new DashboardViewModel());
        }
        catch (Exception)
        {
            ViewBag.ErrorMessage =
                "Something went wrong while loading the dashboard. Please try again later.";

            return View(new DashboardViewModel());
        }
    }


    [HttpGet]
    public async Task<IActionResult> ExportSummary(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        if (!IsDashboardAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (fromDate > toDate ||
            toDate.DayNumber - fromDate.DayNumber > 365)
        {
            return BadRequest("Please select a valid date range within 366 days.");
        }

        try
        {
            var fileBytes = await _dashboardApiService.ExportSummaryAsync(
                fromDate,
                toDate,
                cancellationToken);

            var fileName =
                $"Dashboard-Summary-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xlsx";

            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }

        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to connect to the Backend API. Please try again later.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["ErrorMessage"] =
                "The export request timed out. Please try again.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
    }


    [HttpGet]
    public async Task<IActionResult> ExportSlaPerformance(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        if (!IsDashboardAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (fromDate > toDate ||
            toDate.DayNumber - fromDate.DayNumber > 365)
        {
            return BadRequest("Please select a valid date range within 366 days.");
        }

        try
        {
            var fileBytes = await _dashboardApiService.ExportSlaPerformanceAsync(
                fromDate,
                toDate,
                cancellationToken);

            var fileName =
                $"SLA-Performance-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xlsx";

            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to connect to the Backend API. Please try again later.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["ErrorMessage"] =
                "The export request timed out. Please try again.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
    }


    [HttpGet]
    public async Task<IActionResult> ExportStaffPerformance(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        if (!IsDashboardAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (fromDate > toDate ||
            toDate.DayNumber - fromDate.DayNumber > 365)
        {
            return BadRequest("Please select a valid date range within 366 days.");
        }

        try
        {
            var fileBytes = await _dashboardApiService.ExportStaffPerformanceAsync(
                fromDate,
                toDate,
                cancellationToken);

            var fileName =
                $"Staff-Performance-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xlsx";

            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to connect to the Backend API. Please try again later.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["ErrorMessage"] =
                "The export request timed out. Please try again.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
    }


    [HttpGet]
    public async Task<IActionResult> ExportDepartmentPerformance(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        if (!IsDashboardAuthorized())
        {
            return RedirectToAction("Login", "Account");
        }

        if (fromDate > toDate ||
            toDate.DayNumber - fromDate.DayNumber > 365)
        {
            return BadRequest("Please select a valid date range within 366 days.");
        }

        try
        {
            var fileBytes = await _dashboardApiService.ExportDepartmentPerformanceAsync(
                fromDate,
                toDate,
                cancellationToken);

            var fileName =
                $"Department-Performance-{fromDate:yyyyMMdd}-{toDate:yyyyMMdd}.xlsx";

            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }
        catch (UnauthorizedAccessException)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Account");
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] =
                "Unable to connect to the Backend API. Please try again later.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["ErrorMessage"] =
                "The export request timed out. Please try again.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    range = "Custom",
                    fromDate,
                    toDate
                });
        }
    }


}
