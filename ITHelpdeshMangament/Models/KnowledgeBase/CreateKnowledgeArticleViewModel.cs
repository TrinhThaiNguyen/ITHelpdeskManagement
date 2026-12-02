
using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.KnowledgeBase;

public class CreateKnowledgeArticleViewModel
{
    [Required(ErrorMessage = "Article title is required.")]
    [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Summary is required.")]
    [StringLength(500, ErrorMessage = "Summary cannot exceed 500 characters.")]
    public string Summary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Article content is required.")]
    public string Content { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    public Guid CategoryId { get; set; }

    public List<KnowledgeArticleCategoryViewModel> Categories { get; set; } = [];
}
