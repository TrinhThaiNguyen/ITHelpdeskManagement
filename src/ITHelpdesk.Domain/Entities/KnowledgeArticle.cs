using ITHelpdesk.Domain.Common;
using ITHelpdesk.Domain.Enums;

namespace ITHelpdesk.Domain.Entities;

public class KnowledgeArticle : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public Guid AuthorId { get; set; }

    public KnowledgeArticleStatus Status { get; set; }
        = KnowledgeArticleStatus.Draft;

    public int ViewCount { get; set; }

    public int HelpfulCount { get; set; }

    public int NotHelpfulCount { get; set; }

    public DateTime? PublishedAt { get; set; }

    public TicketCategory Category { get; set; } = null!;

    public Employee Author { get; set; } = null!;

    public ICollection<KnowledgeArticleFeedback> Feedbacks { get; set; }
        = new List<KnowledgeArticleFeedback>();
}
