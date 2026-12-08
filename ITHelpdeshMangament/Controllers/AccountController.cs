
using ITHelpdeshMangament.Models.Auth;
using ITHelpdeshMangament.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpdeshMangament.Controllers;

public class AccountController : Controller
{
    private readonly AuthApiService _authApiService;

    public AccountController(AuthApiService authApiService)
    {
        _authApiService = authApiService;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _authApiService.LoginAsync(
                model,
                cancellationToken);

            if (result == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");

                return View(model);
            }

            var isAuthorized = result.Roles.Any(role =>
                role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("ITStaff", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase));

            if (!isAuthorized)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account does not have a supported role.");

                return View(model);
            }

            if (string.IsNullOrWhiteSpace(result.AccessToken) ||
                string.IsNullOrWhiteSpace(result.RefreshToken))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Authentication response is incomplete. Please try again.");

                return View(model);
            }

            // Clear old session before establishing a new login session.
            HttpContext.Session.Clear();

            HttpContext.Session.SetString(
                "AccessToken",
                result.AccessToken);

            HttpContext.Session.SetString(
                "RefreshToken",
                result.RefreshToken);

            HttpContext.Session.SetString(
                "UserId",
                result.UserId.ToString());

            HttpContext.Session.SetString(
                "Email",
                result.Email);

            HttpContext.Session.SetString(
                "Roles",
                string.Join(",", result.Roles));

            HttpContext.Session.SetString(
                "ExpiresAtUtc",
                result.ExpiresAtUtc.ToString("O"));

            HttpContext.Session.SetString(
                "RefreshTokenExpiresAtUtc",
                result.RefreshTokenExpiresAtUtc.ToString("O"));

            if (result.EmployeeId.HasValue)
            {
                HttpContext.Session.SetString(
                    "EmployeeId",
                    result.EmployeeId.Value.ToString());
            }

            if (result.Roles.Any(role =>
                role.Equals("Requester", StringComparison.OrdinalIgnoreCase)))
            {
                return RedirectToAction("MyTickets", "Tickets");
            }

            return RedirectToAction("Index", "Dashboard");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to connect to the backend API. Please try again.");
        }
        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(
                string.Empty,
                "The backend API took too long to respond. Please try again.");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();

        return RedirectToAction("Login");
    }
}
