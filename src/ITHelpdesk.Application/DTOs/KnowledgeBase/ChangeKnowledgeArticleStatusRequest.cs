
using System.ComponentModel.DataAnnotations;
using ITHelpdesk.Domain.Enums;

namespace ITHelpdesk.Application.DTOs.KnowledgeBase;

public class ChangeKnowledgeArticleStatusRequest
{
    [Required]
    [EnumDataType(typeof(KnowledgeArticleStatus))]
    public KnowledgeArticleStatus Status { get; set; }
}
