
namespace ITHelpdeshMangament.Models.KnowledgeBase;

public class KnowledgeArticleListViewModel
{
    public List<KnowledgeArticleItemViewModel> Items { get; set; } = [];

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages =>
        (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    public string? SearchTerm { get; set; }

    public Guid? CategoryId { get; set; }

    public int? Status { get; set; }

    public List<KnowledgeArticleCategoryViewModel> Categories { get; set; } = [];
}

public class KnowledgeArticleItemViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string AuthorName { get; set; } = string.Empty;

    public int Status { get; set; }

    public int ViewCount { get; set; }

    public int HelpfulCount { get; set; }

    public int NotHelpfulCount { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class KnowledgeArticleCategoryViewModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}