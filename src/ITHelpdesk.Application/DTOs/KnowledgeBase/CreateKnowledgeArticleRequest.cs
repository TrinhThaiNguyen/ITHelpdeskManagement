using System.ComponentModel.DataAnnotations;

namespace ITHelpdesk.Application.DTOs.KnowledgeBase;

public class CreateKnowledgeArticleRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Summary { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }
}
