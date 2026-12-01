using ITHelpdeshMangament.Models.Tickets;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ITHelpdeshMangament.Services.Tickets;

public class TicketReopenRequestApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public TicketReopenRequestApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<TicketReopenRequestViewModel?> CreateAsync(
        Guid ticketId,
        CreateTicketReopenRequestViewModel model,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<CreateTicketReopenRequestViewModel,
            TicketReopenRequestViewModel>(
                HttpMethod.Post,
                $"api/ticket-reopen-requests/tickets/{ticketId}",
                model,
                cancellationToken);
    }

    public async Task<List<TicketReopenRequestViewModel>> GetByTicketIdAsync(
        Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<List<TicketReopenRequestViewModel>>(
            $"api/ticket-reopen-requests/tickets/{ticketId}",
            cancellationToken) ?? [];
    }

    public async Task<TicketReopenRequestListViewModel> GetPagedAsync(
        TicketReopenRequestListViewModel filters,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>
        {
            $"pageNumber={filters.PageNumber}",
            $"pageSize={filters.PageSize}",
            $"sortBy={Uri.EscapeDataString(filters.SortBy)}",
            $"sortDescending={filters.SortDescending.ToString().ToLowerInvariant()}"
        };

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            query.Add(
                $"searchTerm={Uri.EscapeDataString(filters.SearchTerm)}");
        }

        if (filters.Status.HasValue)
        {
            query.Add($"status={filters.Status.Value}");
        }

        var url = "api/ticket-reopen-requests?" +
                  string.Join("&", query);

        var result = await GetAsync<TicketReopenRequestPagedResponseViewModel>(
            url,
            cancellationToken);

        return new TicketReopenRequestListViewModel
        {
            Items = result?.Items ?? [],
            PageNumber = result?.PageNumber ?? filters.PageNumber,
            PageSize = result?.PageSize ?? filters.PageSize,
            TotalCount = result?.TotalCount ?? 0,
            SearchTerm = filters.SearchTerm,
            Status = filters.Status,
            SortBy = filters.SortBy,
            SortDescending = filters.SortDescending
        };
    }

    public async Task<TicketReopenRequestViewModel?> ReviewAsync(
        Guid requestId,
        ReviewTicketReopenRequestViewModel model,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<object, TicketReopenRequestViewModel>(
            HttpMethod.Patch,
            $"api/ticket-reopen-requests/{requestId}/review",
                new
                {
                    IsApproved = model.IsApproved
                        ?? throw new ArgumentException(
                            "Please select Approve or Reject."),
                    model.ReviewReason
                },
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

    private async Task<TResult?> SendAsync<TBody, TResult>(
        HttpMethod method,
        string url,
        TBody body,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, url);

        request.Content = JsonContent.Create(body);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<TResult>(
            JsonOptions,
            cancellationToken);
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
                "You are not authorized to access reopen requests.");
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
