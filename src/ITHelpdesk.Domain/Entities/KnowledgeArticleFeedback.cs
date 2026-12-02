using ITHelpdesk.Domain.Common;

namespace ITHelpdesk.Domain.Entities;

public class KnowledgeArticleFeedback : BaseEntity
{
    public Guid ArticleId { get; set; }

    public Guid UserId { get; set; }

    public bool IsHelpful { get; set; }

    public KnowledgeArticle Article { get; set; } = null!;
}
