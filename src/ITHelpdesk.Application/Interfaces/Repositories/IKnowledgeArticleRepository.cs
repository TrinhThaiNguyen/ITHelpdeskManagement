
using ITHelpdesk.Application.DTOs.KnowledgeBase;
using ITHelpdesk.Domain.Entities;

namespace ITHelpdesk.Application.Interfaces.Repositories;

public interface IKnowledgeArticleRepository
{
    Task<KnowledgeArticle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<KnowledgeArticle?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<KnowledgeArticle?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeArticle>> GetPagedAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        Guid? authorId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        Guid? authorId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<KnowledgeArticle>> GetRelatedPublishedAsync(
        string keyword,
        int take = 5,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsBySlugAsync(
        string slug,
        Guid? excludeArticleId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        KnowledgeArticle article,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        KnowledgeArticle article,
        CancellationToken cancellationToken = default);

    Task<KnowledgeArticleFeedback?> GetFeedbackAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddFeedbackAsync(
        KnowledgeArticleFeedback feedback,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<KnowledgeBaseAnalyticsResponse> GetAnalyticsAsync(
        CancellationToken cancellationToken = default);
}
