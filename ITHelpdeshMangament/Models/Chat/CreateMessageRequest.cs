
using System.ComponentModel.DataAnnotations;

namespace ITHelpdeshMangament.Models.Chat;

public class CreateMessageRequest
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}
