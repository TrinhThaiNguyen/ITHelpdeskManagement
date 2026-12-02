namespace ITHelpdeshMangament.Models.KnowledgeBase;

public class KnowledgeBaseAnalyticsViewModel
{
    public int TotalArticles { get; set; }
    public int DraftCount { get; set; }
    public int PublishedCount { get; set; }
    public int ArchivedCount { get; set; }

    public int TotalViews { get; set; }
    public int TotalHelpful { get; set; }
    public int TotalNotHelpful { get; set; }
    public double HelpfulnessRate { get; set; }

    public List<KnowledgeArticleStatusStatisticViewModel>
        ArticlesByStatus
    { get; set; } = [];

    public List<KnowledgeArticleCategoryStatisticViewModel>
        ArticlesByCategory
    { get; set; } = [];

    public List<KnowledgeArticleRankingViewModel>
        MostViewedArticles
    { get; set; } = [];

    public List<KnowledgeArticleRankingViewModel>
        MostHelpfulArticles
    { get; set; } = [];

    public List<KnowledgeArticleRankingViewModel>
        LeastViewedArticles
    { get; set; } = [];
}

public class KnowledgeArticleStatusStatisticViewModel
{
    public string StatusName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class KnowledgeArticleCategoryStatisticViewModel
{
    public string CategoryName { get; set; } = string.Empty;
    public int ArticleCount { get; set; }
    public int TotalViews { get; set; }
}

public class KnowledgeArticleRankingViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int ViewCount { get; set; }
    public int HelpfulCount { get; set; }
    public int NotHelpfulCount { get; set; }
}