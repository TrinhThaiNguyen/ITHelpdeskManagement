using System.Globalization;
using System.Text;
using ITHelpdesk.Application.DTOs.KnowledgeBase;
using ITHelpdesk.Application.DTOs.Pagination;
using ITHelpdesk.Application.Interfaces.Repositories;
using ITHelpdesk.Application.Interfaces.Services;
using ITHelpdesk.Domain.Entities;
using ITHelpdesk.Domain.Enums;

namespace ITHelpdesk.Application.Services;

public class KnowledgeArticleService : IKnowledgeArticleService
{
    private readonly IKnowledgeArticleRepository _repository;
    private readonly ITicketCategoryRepository _categoryRepository;

    public KnowledgeArticleService(
        IKnowledgeArticleRepository repository,
        ITicketCategoryRepository categoryRepository)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
    }


    public async Task<PagedResponse<KnowledgeArticleResponse>> GetPagedAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        int pageNumber,
        int pageSize,
        bool publishedOnly,
        Guid? authorId = null,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var effectiveStatus = publishedOnly
            ? (int)KnowledgeArticleStatus.Published
            : status;

        var articles = await _repository.GetPagedAsync(
            keyword,
            categoryId,
            effectiveStatus,
            authorId,
            pageNumber,
            pageSize,
            cancellationToken);

        var totalCount = await _repository.CountAsync(
            keyword,
            categoryId,
            effectiveStatus,
            authorId,
            cancellationToken);

        return new PagedResponse<KnowledgeArticleResponse>
        {
            Items = articles.Select(MapToResponse).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IReadOnlyList<KnowledgeArticleResponse>> GetRelatedPublishedAsync(
    string keyword,
    int take = 5,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return [];

        var articles = await _repository.GetRelatedPublishedAsync(
            keyword.Trim(),
            take,
            cancellationToken);

        return articles.Select(MapToResponse).ToList();
    }

    public async Task<KnowledgeArticleResponse?> GetByIdAsync(
        Guid id,
        bool publishedOnly,
        CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByIdForUpdateAsync(
            id,
            cancellationToken);

        if (article == null)
            return null;

        if (publishedOnly &&
            article.Status != KnowledgeArticleStatus.Published)
            return null;

        article.ViewCount++;

        await _repository.SaveChangesAsync(cancellationToken);

        return MapToResponse(article);
    }

    public async Task<Guid> CreateAsync(
        CreateKnowledgeArticleRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(
            request.CategoryId,
            cancellationToken);

        if (category == null || !category.IsActive)
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");

        var slug = await GenerateUniqueSlugAsync(
            request.Title,
            null,
            cancellationToken);

        var article = new KnowledgeArticle
        {
            Title = request.Title.Trim(),
            Slug = slug,
            Summary = request.Summary.Trim(),
            Content = request.Content.Trim(),
            CategoryId = request.CategoryId,
            AuthorId = authorId,
            Status = KnowledgeArticleStatus.Draft
        };

        await _repository.AddAsync(article, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return article.Id;
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        UpdateKnowledgeArticleRequest request,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByIdForUpdateAsync(
            id,
            cancellationToken);

        if (article == null)
            return false;

        if (!isAdmin && article.AuthorId != currentUserId)
            throw new UnauthorizedAccessException(
                "You are not allowed to edit this article.");

        if (article.Status == KnowledgeArticleStatus.Archived)
            throw new InvalidOperationException(
                "Archived articles cannot be edited.");

        var category = await _categoryRepository.GetByIdAsync(
            request.CategoryId,
            cancellationToken);

        if (category == null || !category.IsActive)
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");

        article.Title = request.Title.Trim();
        article.Slug = await GenerateUniqueSlugAsync(
            request.Title,
            article.Id,
            cancellationToken);
        article.Summary = request.Summary.Trim();
        article.Content = request.Content.Trim();
        article.CategoryId = request.CategoryId;
        article.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(article, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ChangeStatusAsync(
        Guid id,
        int status,
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(typeof(KnowledgeArticleStatus), status))
            throw new ArgumentException("Invalid article status.");

        var article = await _repository.GetByIdForUpdateAsync(
            id,
            cancellationToken);

        if (article == null)
            return false;

        if (!isAdmin && article.AuthorId != currentUserId)
            throw new UnauthorizedAccessException(
                "You are not allowed to change this article.");

        var newStatus = (KnowledgeArticleStatus)status;

        if (article.Status == KnowledgeArticleStatus.Archived &&
            newStatus != KnowledgeArticleStatus.Archived)
            throw new InvalidOperationException(
                "Archived articles cannot be restored through this operation.");

        if (newStatus == KnowledgeArticleStatus.Published &&
            article.PublishedAt == null)
            article.PublishedAt = DateTime.UtcNow;

        article.Status = newStatus;
        article.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(article, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> SubmitFeedbackAsync(
        Guid articleId,
        Guid userId,
        bool isHelpful,
        CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByIdForUpdateAsync(
            articleId,
            cancellationToken);

        if (article == null ||
            article.Status != KnowledgeArticleStatus.Published)
            return false;

        var existingFeedback = await _repository.GetFeedbackAsync(
            articleId,
            userId,
            cancellationToken);

        if (existingFeedback != null)
        {
            if (existingFeedback.IsHelpful == isHelpful)
                return true;

            if (existingFeedback.IsHelpful)
                article.HelpfulCount--;
            else
                article.NotHelpfulCount--;

            existingFeedback.IsHelpful = isHelpful;
        }
        else
        {
            var feedback = new KnowledgeArticleFeedback
            {
                ArticleId = articleId,
                UserId = userId,
                IsHelpful = isHelpful
            };

            await _repository.AddFeedbackAsync(
                feedback,
                cancellationToken);
        }

        if (isHelpful)
            article.HelpfulCount++;
        else
            article.NotHelpfulCount++;

        await _repository.UpdateAsync(article, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task<string> GenerateUniqueSlugAsync(
        string title,
        Guid? excludeArticleId,
        CancellationToken cancellationToken)
    {
        var baseSlug = CreateSlug(title);
        var slug = baseSlug;
        var suffix = 1;

        while (await _repository.ExistsBySlugAsync(
            slug,
            excludeArticleId,
            cancellationToken))
        {
            suffix++;
            slug = $"{baseSlug}-{suffix}";
        }

        return slug;
    }

    private static string CreateSlug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder();

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) ==
                UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsLetterOrDigit(character))
                builder.Append(character);
            else if (builder.Length > 0 && builder[^1] != '-')
                builder.Append('-');
        }

        var slug = builder.ToString().Trim('-');

        return string.IsNullOrWhiteSpace(slug)
            ? "knowledge-article"
            : slug;
    }

    public async Task<KnowledgeBaseAnalyticsResponse> GetAnalyticsAsync(
    CancellationToken cancellationToken = default)
    {
        return await _repository.GetAnalyticsAsync(cancellationToken);
    }

    private static KnowledgeArticleResponse MapToResponse(
        KnowledgeArticle article)
    {
        return new KnowledgeArticleResponse
        {
            Id = article.Id,
            Title = article.Title,
            Slug = article.Slug,
            Summary = article.Summary,
            Content = article.Content,
            CategoryId = article.CategoryId,
            CategoryName = article.Category?.Name ?? string.Empty,
            AuthorId = article.AuthorId,
            AuthorName = article.Author?.FullName ?? string.Empty,
            Status = article.Status,
            ViewCount = article.ViewCount,
            HelpfulCount = article.HelpfulCount,
            NotHelpfulCount = article.NotHelpfulCount,
            PublishedAt = article.PublishedAt,
            CreatedAt = article.CreatedAt
        };
    }
}