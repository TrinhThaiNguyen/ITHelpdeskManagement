
using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.KnowledgeBase;

public class KnowledgeArticleFeedbackViewModel
{
    [Required]
    public Guid ArticleId { get; set; }

    [Required]
    public bool IsHelpful { get; set; }
}
