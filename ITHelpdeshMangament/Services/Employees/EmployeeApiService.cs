using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ITHelpdeshMangament.Models.Employees;

namespace ITHelpdeshMangament.Services.Employees;

public class EmployeeApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public EmployeeApiService(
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

    private async Task SendWithoutResponseAsync(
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
        }
    }

    public async Task<List<EmployeeViewModel>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            "api/employees");

        return await SendAsync<List<EmployeeViewModel>>(
            request,
            cancellationToken) ?? [];
    }

    public async Task<EmployeeViewModel?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"api/employees/{id}");

        return await SendAsync<EmployeeViewModel>(
            request,
            cancellationToken);
    }

    public async Task<Guid> CreateAsync(
        EmployeeFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Post,
            "api/employees");

        request.Content = JsonContent.Create(
            new
            {
                model.FullName,
                model.Email,
                model.PhoneNumber,
                model.DepartmentId
            },
            options: JsonOptions);

        var result = await SendAsync<CreateEmployeeResponse>(
            request,
            cancellationToken);

        if (result is null || result.Id == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The API did not return a valid employee ID.");
        }

        return result.Id;
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Put,
            $"api/employees/{id}");

        request.Content = JsonContent.Create(
            new
            {
                model.FullName,
                model.Email,
                model.PhoneNumber,
                model.DepartmentId
            },
            options: JsonOptions);

        await SendWithoutResponseAsync(request, cancellationToken);
    }

    public async Task DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Delete,
            $"api/employees/{id}");

        await SendWithoutResponseAsync(request, cancellationToken);
    }

    private class CreateEmployeeResponse
    {
        public Guid Id { get; set; }
    }
}
