using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ITHelpdeshMangament.Models.Departments;

namespace ITHelpdeshMangament.Services.Departments;

public class DepartmentApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public DepartmentApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    private HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url)
    {
        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    private async Task<T?> SendAsync<T>(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await _httpClient.SendAsync(
            request,
            cancellationToken))
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedAccessException(
                    "Authentication session has expired.");
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new HttpRequestException(
                    "You are not authorized to perform this operation.",
                    null,
                    HttpStatusCode.Forbidden);
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<T>(
                JsonOptions,
                cancellationToken);
        }
    }

    public async Task<List<DepartmentViewModel>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            "api/departments");

        return await SendAsync<List<DepartmentViewModel>>(
            request,
            cancellationToken) ?? [];
    }

    public async Task<DepartmentViewModel?> GetByIdAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"api/departments/{id}");

        return await SendAsync<DepartmentViewModel>(
            request,
            cancellationToken);
    }

    public async Task<List<DepartmentViewModel>> GetActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var departments = await GetAllAsync(cancellationToken);

        return departments
            .Where(department => department.IsActive)
            .OrderBy(department => department.Name)
            .ToList();
    }

    public async Task<bool> CreateAsync(
        DepartmentFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            "api/departments");

        request.Content = JsonContent.Create(new
        {
            name = model.Name,
            description = model.Description
        });

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpRequestException(
                "You are not authorized to perform this operation.",
                null,
                HttpStatusCode.Forbidden);
        }

        response.EnsureSuccessStatusCode();

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateAsync(
    Guid id,
    DepartmentFormViewModel model,
    CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Put,
            $"api/departments/{id}");

        request.Content = JsonContent.Create(new
        {
            name = model.Name,
            description = model.Description
        });

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpRequestException(
                "You are not authorized to perform this operation.",
                null,
                HttpStatusCode.Forbidden);
        }

        response.EnsureSuccessStatusCode();

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeactivateAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Delete,
            $"api/departments/{id}");

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpRequestException(
                "You are not authorized to perform this operation.",
                null,
                HttpStatusCode.Forbidden);
        }

        response.EnsureSuccessStatusCode();

        return response.IsSuccessStatusCode;
    }
}
