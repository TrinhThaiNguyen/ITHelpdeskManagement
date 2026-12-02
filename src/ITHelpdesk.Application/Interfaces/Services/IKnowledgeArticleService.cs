
using ITHelpdesk.Application.DTOs.KnowledgeBase;
using ITHelpdesk.Application.DTOs.Pagination;

namespace ITHelpdesk.Application.Interfaces.Services;

public interface IKnowledgeArticleService
{
    Task<PagedResponse<KnowledgeArticleResponse>> GetPagedAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        int pageNumber,
        int pageSize,
        bool publishedOnly,
        Guid? authorId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeArticleResponse>> GetRelatedPublishedAsync(
        string keyword,
        int take = 5,
        CancellationToken cancellationToken = default);

    Task<KnowledgeArticleResponse?> GetByIdAsync(
        Guid id,
        bool publishedOnly,
        CancellationToken cancellationToken = default);

    Task<Guid> CreateAsync(
        CreateKnowledgeArticleRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
        Guid id,
        UpdateKnowledgeArticleRequest request,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool> ChangeStatusAsync(
        Guid id,
        int status,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<bool> SubmitFeedbackAsync(
        Guid articleId,
        Guid userId,
        bool isHelpful,
        CancellationToken cancellationToken = default);

    Task<KnowledgeBaseAnalyticsResponse> GetAnalyticsAsync(
        CancellationToken cancellationToken = default);
}
