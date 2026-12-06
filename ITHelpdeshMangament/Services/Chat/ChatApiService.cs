
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ITHelpdeshMangament.Models.Chat;

namespace ITHelpdeshMangament.Services.Chat;

public class ChatApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ChatApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetAccessToken()
    {
        var token = _httpContextAccessor.HttpContext?
            .Session.GetString("AccessToken");

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        return token;
    }

    private HttpRequestMessage CreateRequest(
        HttpMethod method,
        string url)
    {
        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                GetAccessToken());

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
            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to access chat.");
            }

            response.EnsureSuccessStatusCode();

            return await response.Content.ReadFromJsonAsync<T>(
                cancellationToken: cancellationToken);
        }
    }

    private async Task SendNoContentAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using (request)
        using (var response = await _httpClient.SendAsync(
            request,
            cancellationToken))
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new UnauthorizedAccessException(
                    "You are not authorized to access chat.");
            }

            response.EnsureSuccessStatusCode();
        }
    }

    public async Task<PagedResponse<ConversationDto>>
        GetConversationsAsync(
            int pageNumber = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
    {
        var url =
            $"api/chat/conversations?pageNumber={pageNumber}&pageSize={pageSize}";

        var request = CreateRequest(HttpMethod.Get, url);

        return await SendAsync<PagedResponse<ConversationDto>>(
            request,
            cancellationToken) ?? new();
    }

    public async Task<ConversationDto?> GetOrCreateConversationAsync(
        Guid recipientId,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/chat/conversations/{recipientId}";

        var request = CreateRequest(HttpMethod.Post, url);

        return await SendAsync<ConversationDto>(
            request,
            cancellationToken);
    }

    public async Task<PagedResponse<ChatMessageDto>>
        GetMessagesAsync(
            Guid conversationId,
            int pageNumber = 1,
            int pageSize = 50,
            CancellationToken cancellationToken = default)
    {
        var url =
            $"api/chat/conversations/{conversationId}/messages" +
            $"?pageNumber={pageNumber}&pageSize={pageSize}";

        var request = CreateRequest(HttpMethod.Get, url);

        return await SendAsync<PagedResponse<ChatMessageDto>>(
            request,
            cancellationToken) ?? new();
    }

    public async Task<ChatMessageDto?> SendMessageAsync(
        Guid conversationId,
        CreateMessageRequest message,
        CancellationToken cancellationToken = default)
    {
        var url =
            $"api/chat/conversations/{conversationId}/messages";

        var request = CreateRequest(HttpMethod.Post, url);

        request.Content = JsonContent.Create(message);

        return await SendAsync<ChatMessageDto>(
            request,
            cancellationToken);
    }

    public Task MarkAsReadAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var url =
            $"api/chat/conversations/{conversationId}/read";

        var request = CreateRequest(HttpMethod.Patch, url);

        return SendNoContentAsync(
            request,
            cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(
     CancellationToken cancellationToken = default)
    {
        var request = CreateRequest(
            HttpMethod.Get,
            "api/chat/unread-count");

        var result = await SendAsync<UnreadCountResponse>(
            request,
            cancellationToken);

        return result?.UnreadCount ?? 0;
    }

    private sealed class UnreadCountResponse
    {
        public int UnreadCount { get; set; }
    }

    public async Task<PagedResponse<ChatUserDto>> SearchUsersAsync(
    string? searchTerm,
    int pageNumber = 1,
    int pageSize = 20,
    CancellationToken cancellationToken = default)
    {
        var query = System.Web.HttpUtility.ParseQueryString(string.Empty);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query["searchTerm"] = searchTerm.Trim();

        query["pageNumber"] = pageNumber.ToString();
        query["pageSize"] = pageSize.ToString();

        var url = $"api/chat/users?{query}";

        var request = CreateRequest(HttpMethod.Get, url);

        return await SendAsync<PagedResponse<ChatUserDto>>(
            request,
            cancellationToken) ?? new();
    }

    public async Task<ChatMessageDto?> UpdateMessageAsync(
    Guid messageId,
    CreateMessageRequest message,
    CancellationToken cancellationToken = default)
    {
        var url = $"api/chat/messages/{messageId}";

        var request = CreateRequest(HttpMethod.Put, url);

        request.Content = JsonContent.Create(message);

        return await SendAsync<ChatMessageDto>(
            request,
            cancellationToken);
    }

    public Task DeleteMessageAsync(
    Guid messageId,
    CancellationToken cancellationToken = default)
    {
        var url = $"api/chat/messages/{messageId}";

        var request = CreateRequest(HttpMethod.Delete, url);

        return SendNoContentAsync(
            request,
            cancellationToken);
    }
}
