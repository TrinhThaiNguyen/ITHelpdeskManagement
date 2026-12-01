
using ITHelpdeshMangament.Models.Notifications;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ITHelpdeshMangament.Services.Notifications;

public class NotificationApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public NotificationApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<NotificationListViewModel> GetMyNotificationsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var items = await GetAsync<List<NotificationViewModel>>(
            $"api/notifications?page={page}&pageSize={pageSize}",
            cancellationToken);

        var unread = await GetAsync<NotificationUnreadCountViewModel>(
            "api/notifications/unread-count",
            cancellationToken);

        return new NotificationListViewModel
        {
            Items = items ?? [],
            Page = page,
            PageSize = pageSize,
            UnreadCount = unread?.UnreadCount ?? 0
        };
    }

    public async Task<int> GetUnreadCountAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<NotificationUnreadCountViewModel>(
            "api/notifications/unread-count",
            cancellationToken);

        return result?.UnreadCount ?? 0;
    }

    public async Task MarkAsReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        await SendNoContentAsync(
            HttpMethod.Patch,
            $"api/notifications/{notificationId}/read",
            cancellationToken);
    }

    public async Task MarkAllAsReadAsync(
        CancellationToken cancellationToken = default)
    {
        await SendNoContentAsync(
            HttpMethod.Patch,
            "api/notifications/read-all",
            cancellationToken);
    }

    private async Task<T?> GetAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get, url);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<T>(
            JsonOptions,
            cancellationToken);
    }

    private async Task SendNoContentAsync(
        HttpMethod method,
        string url,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, url);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);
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

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException(
                "You are not authorized to access notifications.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                string.IsNullOrWhiteSpace(error)
                    ? $"API request failed with status {(int)response.StatusCode}."
                    : error,
                null,
                response.StatusCode);
        }
    }
}

public class NotificationUnreadCountViewModel
{
    public int UnreadCount { get; set; }
}
