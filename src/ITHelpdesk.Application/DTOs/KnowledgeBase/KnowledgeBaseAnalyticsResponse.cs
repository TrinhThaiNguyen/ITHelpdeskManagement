
namespace ITHelpdesk.Application.DTOs.KnowledgeBase;

public class KnowledgeBaseAnalyticsResponse
{
    public int TotalArticles { get; set; }

    public int DraftCount { get; set; }

    public int PublishedCount { get; set; }

    public int ArchivedCount { get; set; }

    public int TotalViews { get; set; }

    public int TotalHelpful { get; set; }

    public int TotalNotHelpful { get; set; }

    public double HelpfulnessRate { get; set; }

    public List<KnowledgeArticleStatusStatistic> ArticlesByStatus { get; set; } = [];

    public List<KnowledgeArticleCategoryStatistic> ArticlesByCategory { get; set; } = [];

    public List<KnowledgeArticleRanking> MostViewedArticles { get; set; } = [];

    public List<KnowledgeArticleRanking> MostHelpfulArticles { get; set; } = [];

    public List<KnowledgeArticleRanking> LeastViewedArticles { get; set; } = [];
}

public class KnowledgeArticleStatusStatistic
{
    public string StatusName { get; set; } = string.Empty;

    public int Count { get; set; }
}

public class KnowledgeArticleCategoryStatistic
{
    public string CategoryName { get; set; } = string.Empty;

    public int ArticleCount { get; set; }

    public int TotalViews { get; set; }
}

public class KnowledgeArticleRanking
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public int ViewCount { get; set; }

    public int HelpfulCount { get; set; }

    public int NotHelpfulCount { get; set; }
}
