
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ITHelpdeshMangament.Models.KnowledgeBase;

namespace ITHelpdeshMangament.Services.KnowledgeBase;

public class KnowledgeArticleApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public KnowledgeArticleApiService(
        HttpClient httpClient,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(
        HttpMethod method,
        string url,
        CancellationToken cancellationToken)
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

    public async Task<KnowledgeArticleListViewModel> GetPagedAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>
        {
            $"pageNumber={Math.Max(1, pageNumber)}",
            $"pageSize={Math.Clamp(pageSize, 1, 100)}"
        };

        if (!string.IsNullOrWhiteSpace(keyword))
            parameters.Add($"keyword={Uri.EscapeDataString(keyword.Trim())}");

        if (categoryId.HasValue)
            parameters.Add($"categoryId={categoryId.Value}");

        if (status.HasValue)
            parameters.Add($"status={status.Value}");

        var url = $"api/knowledge-articles?{string.Join("&", parameters)}";

        using var request = await CreateRequestAsync(
            HttpMethod.Get, url, cancellationToken);

        return await SendAsync<KnowledgeArticleListViewModel>(
            request, cancellationToken)
            ?? new KnowledgeArticleListViewModel();
    }

    public async Task<KnowledgeArticleListViewModel> GetMyArticlesAsync(
    string? keyword,
    Guid? categoryId,
    int? status,
    int pageNumber,
    int pageSize,
    CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>
    {
        $"pageNumber={Math.Max(1, pageNumber)}",
        $"pageSize={Math.Clamp(pageSize, 1, 100)}"
    };

        if (!string.IsNullOrWhiteSpace(keyword))
            parameters.Add($"keyword={Uri.EscapeDataString(keyword.Trim())}");

        if (categoryId.HasValue)
            parameters.Add($"categoryId={categoryId.Value}");

        if (status.HasValue)
            parameters.Add($"status={status.Value}");

        var url = $"api/knowledge-articles/mine?{string.Join("&", parameters)}";

        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            url,
            cancellationToken);

        return await SendAsync<KnowledgeArticleListViewModel>(
            request,
            cancellationToken)
            ?? new KnowledgeArticleListViewModel();
    }

    public async Task<KnowledgeArticleDetailsViewModel?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            $"api/knowledge-articles/{id}",
            cancellationToken);

        return await SendAsync<KnowledgeArticleDetailsViewModel>(
            request, cancellationToken);
    }

    public async Task<bool> SubmitFeedbackAsync(
        KnowledgeArticleFeedbackViewModel model,
        CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Post,
            $"api/knowledge-articles/{model.ArticleId}/feedback",
            cancellationToken);

        request.Content = JsonContent.Create(
            new { model.IsHelpful },
            options: JsonOptions);

        using var response = await _httpClient.SendAsync(
            request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new UnauthorizedAccessException(
                "Authentication session has expired.");
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpRequestException(
                "You are not authorized to submit feedback.",
                null,
                HttpStatusCode.Forbidden);
        }

        return response.IsSuccessStatusCode;
    }

    public async Task<List<KnowledgeArticleCategoryViewModel>> GetCategoriesAsync(
    CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            "api/ticket-categories",
            cancellationToken);

        var categories = await SendAsync<List<KnowledgeArticleCategoryViewModel>>(
            request,
            cancellationToken);

        return categories?
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .ToList() ?? [];
    }

    public async Task<Guid> CreateAsync(
    CreateKnowledgeArticleViewModel model,
    CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Post,
            "api/knowledge-articles",
            cancellationToken);

        request.Content = JsonContent.Create(
            new
            {
                model.Title,
                model.Summary,
                model.Content,
                model.CategoryId
            },
            options: JsonOptions);

        var result = await SendAsync<CreateKnowledgeArticleResponse>(
            request,
            cancellationToken);

        if (result is null || result.Id == Guid.Empty)
        {
            throw new InvalidOperationException(
                "The API did not return a valid article ID.");
        }

        return result.Id;
    }

    public async Task<bool> UpdateAsync(
    Guid id,
    CreateKnowledgeArticleViewModel model,
    CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Put,
            $"api/knowledge-articles/{id}",
            cancellationToken);

        request.Content = JsonContent.Create(
            new
            {
                model.Title,
                model.Summary,
                model.Content,
                model.CategoryId
            },
            options: JsonOptions);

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
                "You are not authorized to update this article.",
                null,
                HttpStatusCode.Forbidden);
        }

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> ChangeStatusAsync(
    Guid id,
    int status,
    CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Patch,
            $"api/knowledge-articles/{id}/status",
            cancellationToken);

        request.Content = JsonContent.Create(
            new { status },
            options: JsonOptions);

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
                "You are not authorized to change this article status.",
                null,
                HttpStatusCode.Forbidden);
        }

        return response.IsSuccessStatusCode;
    }

    public async Task<List<KnowledgeArticleDetailsViewModel>> GetRelatedAsync(
    string keyword,
    int take = 5,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return [];

        var parameters = new List<string>
    {
        $"keyword={Uri.EscapeDataString(keyword.Trim())}",
        $"take={Math.Clamp(take, 1, 5)}"
    };

        var url = $"api/knowledge-articles/related?{string.Join("&", parameters)}";

        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            url,
            cancellationToken);

        return await SendAsync<List<KnowledgeArticleDetailsViewModel>>(
            request,
            cancellationToken) ?? [];
    }

    public async Task<KnowledgeBaseAnalyticsViewModel> GetAnalyticsAsync(
    CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(
            HttpMethod.Get,
            "api/knowledge-articles/analytics",
            cancellationToken);

        return await SendAsync<KnowledgeBaseAnalyticsViewModel>(
            request,
            cancellationToken)
            ?? new KnowledgeBaseAnalyticsViewModel();
    }
}
