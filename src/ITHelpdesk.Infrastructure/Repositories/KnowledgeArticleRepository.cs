
using ITHelpdesk.Application.DTOs.KnowledgeBase;
using ITHelpdesk.Application.Interfaces.Repositories;
using ITHelpdesk.Domain.Entities;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ITHelpdesk.Infrastructure.Repositories;

public class KnowledgeArticleRepository : IKnowledgeArticleRepository
{
    private readonly AppDbContext _context;

    public KnowledgeArticleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<KnowledgeArticle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);
    }

    public async Task<KnowledgeArticle?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticles
            .Include(a => a.Category)
            .Include(a => a.Author)
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);
    }

    public async Task<KnowledgeArticle?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .FirstOrDefaultAsync(
                a => a.Slug == slug,
                cancellationToken);
    }

    public async Task<IReadOnlyList<KnowledgeArticle>> GetPagedAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        Guid? authorId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildQuery(
            keyword,
            categoryId,
            status,
            authorId);

        return await query
            .Include(a => a.Category)
            .Include(a => a.Author)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(
        string? keyword,
        Guid? categoryId,
        int? status,
        Guid? authorId,
        CancellationToken cancellationToken = default)
    {
        return await BuildQuery(
                keyword,
                categoryId,
                status,
                authorId)
            .CountAsync(cancellationToken);
    }

    private IQueryable<KnowledgeArticle> BuildQuery(
        string? keyword,
        Guid? categoryId,
        int? status,
        Guid? authorId)
    {
        var query = _context.KnowledgeArticles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var search = keyword.Trim();

            query = query.Where(a =>
                a.Title.Contains(search) ||
                a.Summary.Contains(search) ||
                a.Content.Contains(search));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(
                a => a.CategoryId == categoryId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(
                a => (int)a.Status == status.Value);
        }

        if (authorId.HasValue)
        {
            query = query.Where(
                a => a.AuthorId == authorId.Value);
        }

        return query;
    }

    public async Task<bool> ExistsBySlugAsync(
        string slug,
        Guid? excludeArticleId = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticles.AnyAsync(
            a => a.Slug == slug &&
                 (!excludeArticleId.HasValue ||
                  a.Id != excludeArticleId.Value),
            cancellationToken);
    }

    public async Task AddAsync(
        KnowledgeArticle article,
        CancellationToken cancellationToken = default)
    {
        await _context.KnowledgeArticles.AddAsync(
            article,
            cancellationToken);
    }

    public Task UpdateAsync(
        KnowledgeArticle article,
        CancellationToken cancellationToken = default)
    {
        _context.KnowledgeArticles.Update(article);
        return Task.CompletedTask;
    }

    public async Task<KnowledgeArticleFeedback?> GetFeedbackAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticleFeedbacks
            .FirstOrDefaultAsync(
                f => f.ArticleId == articleId &&
                     f.UserId == userId,
                cancellationToken);
    }

    public async Task AddFeedbackAsync(
        KnowledgeArticleFeedback feedback,
        CancellationToken cancellationToken = default)
    {
        await _context.KnowledgeArticleFeedbacks.AddAsync(
            feedback,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }


    public async Task<IReadOnlyList<KnowledgeArticle>> GetRelatedPublishedAsync(
        string keyword,
        int take = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return [];

        // Tách từ khóa, loại bỏ dấu câu và các từ quá ngắn.
        var stopWords = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "with", "you",
        "your", "are", "can", "this", "that",
        "from", "into", "have", "has", "our"
    };

        var keywords = keyword
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => new string(
                word.Where(char.IsLetterOrDigit).ToArray()))
            .Where(word =>
                word.Length >= 3 &&
                !stopWords.Contains(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();

        if (keywords.Count == 0)
            return [];

        // Tạo điều kiện OR: chỉ cần khớp một từ khóa.
        var parameter = Expression.Parameter(
            typeof(KnowledgeArticle), "a");

        var title = Expression.Property(
            parameter, nameof(KnowledgeArticle.Title));

        var summary = Expression.Property(
            parameter, nameof(KnowledgeArticle.Summary));

        var content = Expression.Property(
            parameter, nameof(KnowledgeArticle.Content));

        var containsMethod = typeof(string).GetMethod(
            nameof(string.Contains),
            new[] { typeof(string) })!;

        Expression predicateBody = Expression.Constant(false);

        foreach (var word in keywords)
        {
            var value = Expression.Constant(word);

            var titleMatch = Expression.Call(
                title, containsMethod, value);

            var summaryMatch = Expression.Call(
                summary, containsMethod, value);

            var contentMatch = Expression.Call(
                content, containsMethod, value);

            var wordMatch = Expression.OrElse(
                Expression.OrElse(titleMatch, summaryMatch),
                contentMatch);

            predicateBody = Expression.OrElse(
                predicateBody, wordMatch);
        }

        var predicate = Expression.Lambda<
            Func<KnowledgeArticle, bool>>(
            predicateBody, parameter);

        var candidates = await _context.KnowledgeArticles
            .AsNoTracking()
            .Where(a => a.Status ==
                ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Published)
            .Where(predicate)
            .Include(a => a.Category)
            .Include(a => a.Author)
            .ToListAsync(cancellationToken);

        // Ưu tiên khớp tiêu đề, sau đó summary và content.
        var results = candidates
            .OrderByDescending(article =>
                keywords.Sum(word =>
                    article.Title.Contains(
                        word, StringComparison.OrdinalIgnoreCase) ? 3 :
                    article.Summary.Contains(
                        word, StringComparison.OrdinalIgnoreCase) ? 2 :
                    article.Content.Contains(
                        word, StringComparison.OrdinalIgnoreCase) ? 1 : 0))
            .ThenByDescending(article => article.CreatedAt)
            .Take(Math.Clamp(take, 1, 5))
            .ToList();

        Console.WriteLine(
            $"[KnowledgeBase] Keyword: {keyword} | Candidates: {candidates.Count} | Results: {results.Count}");

        return results;
    }

    public async Task<KnowledgeBaseAnalyticsResponse> GetAnalyticsAsync(
    CancellationToken cancellationToken = default)
    {
        var articles = _context.KnowledgeArticles
            .AsNoTracking();

        var totalArticles = await articles.CountAsync(cancellationToken);

        var draftCount = await articles.CountAsync(
            a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Draft,
            cancellationToken);

        var publishedCount = await articles.CountAsync(
            a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Published,
            cancellationToken);

        var archivedCount = await articles.CountAsync(
            a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Archived,
            cancellationToken);

        var totals = await articles
            .GroupBy(a => 1)
            .Select(g => new
            {
                TotalViews = g.Sum(a => a.ViewCount),
                TotalHelpful = g.Sum(a => a.HelpfulCount),
                TotalNotHelpful = g.Sum(a => a.NotHelpfulCount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var articlesByCategory = await articles
            .GroupBy(a => a.Category.Name)
            .Select(g => new KnowledgeArticleCategoryStatistic
            {
                CategoryName = g.Key,
                ArticleCount = g.Count(),
                TotalViews = g.Sum(a => a.ViewCount)
            })
            .OrderByDescending(x => x.ArticleCount)
            .ToListAsync(cancellationToken);

        var mostViewed = await articles
            .Where(a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Published)
            .OrderByDescending(a => a.ViewCount)
            .ThenByDescending(a => a.CreatedAt)
            .Take(5)
            .Select(a => new KnowledgeArticleRanking
            {
                Id = a.Id,
                Title = a.Title,
                CategoryName = a.Category.Name,
                ViewCount = a.ViewCount,
                HelpfulCount = a.HelpfulCount,
                NotHelpfulCount = a.NotHelpfulCount
            })
            .ToListAsync(cancellationToken);

        var mostHelpful = await articles
            .Where(a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Published)
            .OrderByDescending(a => a.HelpfulCount)
            .ThenByDescending(a => a.ViewCount)
            .Take(5)
            .Select(a => new KnowledgeArticleRanking
            {
                Id = a.Id,
                Title = a.Title,
                CategoryName = a.Category.Name,
                ViewCount = a.ViewCount,
                HelpfulCount = a.HelpfulCount,
                NotHelpfulCount = a.NotHelpfulCount
            })
            .ToListAsync(cancellationToken);

        var leastViewed = await articles
            .Where(a => a.Status == ITHelpdesk.Domain.Enums.KnowledgeArticleStatus.Published)
            .OrderBy(a => a.ViewCount)
            .ThenByDescending(a => a.CreatedAt)
            .Take(5)
            .Select(a => new KnowledgeArticleRanking
            {
                Id = a.Id,
                Title = a.Title,
                CategoryName = a.Category.Name,
                ViewCount = a.ViewCount,
                HelpfulCount = a.HelpfulCount,
                NotHelpfulCount = a.NotHelpfulCount
            })
            .ToListAsync(cancellationToken);

        var totalHelpful = totals?.TotalHelpful ?? 0;
        var totalNotHelpful = totals?.TotalNotHelpful ?? 0;
        var feedbackTotal = totalHelpful + totalNotHelpful;

        return new KnowledgeBaseAnalyticsResponse
        {
            TotalArticles = totalArticles,
            DraftCount = draftCount,
            PublishedCount = publishedCount,
            ArchivedCount = archivedCount,
            TotalViews = totals?.TotalViews ?? 0,
            TotalHelpful = totalHelpful,
            TotalNotHelpful = totalNotHelpful,
            HelpfulnessRate = feedbackTotal == 0
                ? 0
                : Math.Round(totalHelpful * 100.0 / feedbackTotal, 2),

            ArticlesByStatus =
            [
                new() { StatusName = "Draft", Count = draftCount },
            new() { StatusName = "Published", Count = publishedCount },
            new() { StatusName = "Archived", Count = archivedCount }
            ],

            ArticlesByCategory = articlesByCategory,
            MostViewedArticles = mostViewed,
            MostHelpfulArticles = mostHelpful,
            LeastViewedArticles = leastViewed
        };
    }
}
