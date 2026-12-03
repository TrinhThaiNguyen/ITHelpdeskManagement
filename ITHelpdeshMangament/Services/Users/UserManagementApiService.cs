
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ITHelpdeshMangament.Models.Users;

namespace ITHelpdeshMangament.Services.Users;

public class UserManagementApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public UserManagementApiService(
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

    public async Task<UserListViewModel> GetUsersAsync(
        string? searchTerm = null,
        string? role = null,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"PageNumber={pageNumber}",
            $"PageSize={pageSize}"
        };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query.Add(
                $"SearchTerm={Uri.EscapeDataString(searchTerm)}");
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            query.Add(
                $"Role={Uri.EscapeDataString(role)}");
        }

        var url = $"api/users?{string.Join("&", query)}";

        using var request = CreateRequest(HttpMethod.Get, url);

        var result = await SendAsync<PagedUsersResponse>(
            request,
            cancellationToken);

        if (result is null)
        {
            return new UserListViewModel();
        }

        return new UserListViewModel
        {
            Users = result.Items ?? [],
            SearchTerm = searchTerm,
            RoleFilter = role,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            HasPreviousPage = result.HasPreviousPage,
            HasNextPage = result.HasNextPage
        };
    }

    public async Task<UserViewModel?> GetUserByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"api/users/{id}");

        return await SendAsync<UserViewModel>(
            request,
            cancellationToken);
    }

    public async Task UpdateUserRoleAsync(
        Guid id,
        UpdateUserRoleViewModel model,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Put,
            $"api/users/{id}/role");

        request.Content = JsonContent.Create(
            new
            {
                newRole = model.NewRole,
                reason = model.Reason
            },
            options: JsonOptions);

        await SendWithoutResponseAsync(request, cancellationToken);
    }

    public async Task<UserRoleHistoryListViewModel> GetUserRoleHistoryAsync(
        Guid id,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(
            HttpMethod.Get,
            $"api/users/{id}/role-history" +
            $"?pageNumber={pageNumber}&pageSize={pageSize}");

        var result = await SendAsync<PagedRoleHistoryResponse>(
            request,
            cancellationToken);

        if (result is null)
        {
            return new UserRoleHistoryListViewModel();
        }

        return new UserRoleHistoryListViewModel
        {
            Items = result.Items ?? [],
            PageNumber = result.PageNumber,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            TotalPages = result.TotalPages,
            HasPreviousPage = result.HasPreviousPage,
            HasNextPage = result.HasNextPage
        };
    }

    private class PagedUsersResponse
    {
        public List<UserViewModel> Items { get; set; } = [];

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }

        public bool HasPreviousPage { get; set; }

        public bool HasNextPage { get; set; }
    }

    private class PagedRoleHistoryResponse
    {
        public List<UserRoleHistoryViewModel> Items { get; set; } = [];

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages { get; set; }

        public bool HasPreviousPage { get; set; }

        public bool HasNextPage { get; set; }
    }
}
