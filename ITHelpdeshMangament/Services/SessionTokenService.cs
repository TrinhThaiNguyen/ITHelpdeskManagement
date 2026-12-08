
using System.Globalization;
using ITHelpdeshMangament.Models.Auth;

namespace ITHelpdeshMangament.Services;

public class SessionTokenService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AuthApiService _authApiService;

    public SessionTokenService(
        IHttpContextAccessor httpContextAccessor,
        AuthApiService authApiService)
    {
        _httpContextAccessor = httpContextAccessor;
        _authApiService = authApiService;
    }

    public async Task<string?> GetValidAccessTokenAsync(
        CancellationToken cancellationToken = default)
    {
        var session = _httpContextAccessor.HttpContext?.Session;

        if (session == null)
        {
            return null;
        }

        var accessToken = session.GetString("AccessToken");
        var expiresAtValue = session.GetString("ExpiresAtUtc");

        if (string.IsNullOrWhiteSpace(accessToken) ||
            !DateTime.TryParse(
                expiresAtValue,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var expiresAt))
        {
            session.Clear();
            return null;
        }

        // Reuse the current JWT if it is valid for more than one minute.
        if (expiresAt.ToUniversalTime() > DateTime.UtcNow.AddMinutes(1))
        {
            return accessToken;
        }

        var refreshToken = session.GetString("RefreshToken");
        var refreshExpiresAtValue =
            session.GetString("RefreshTokenExpiresAtUtc");

        if (string.IsNullOrWhiteSpace(refreshToken) ||
            !DateTime.TryParse(
                refreshExpiresAtValue,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var refreshExpiresAt) ||
            refreshExpiresAt.ToUniversalTime() <= DateTime.UtcNow)
        {
            session.Clear();
            return null;
        }

        var result = await _authApiService.RefreshTokenAsync(
            refreshToken,
            cancellationToken);

        if (result == null ||
            string.IsNullOrWhiteSpace(result.AccessToken) ||
            string.IsNullOrWhiteSpace(result.RefreshToken))
        {
            session.Clear();
            return null;
        }

        // Save the rotated tokens and their expiration times.
        session.SetString("AccessToken", result.AccessToken);
        session.SetString("RefreshToken", result.RefreshToken);

        session.SetString(
            "ExpiresAtUtc",
            result.ExpiresAtUtc.ToUniversalTime().ToString("O"));

        session.SetString(
            "RefreshTokenExpiresAtUtc",
            result.RefreshTokenExpiresAtUtc.ToUniversalTime().ToString("O"));

        session.SetString("UserId", result.UserId.ToString());
        session.SetString("Email", result.Email);
        session.SetString("Roles", string.Join(",", result.Roles));

        if (result.EmployeeId.HasValue)
        {
            session.SetString(
                "EmployeeId",
                result.EmployeeId.Value.ToString());
        }
        else
        {
            session.Remove("EmployeeId");
        }

        return result.AccessToken;
    }
}
