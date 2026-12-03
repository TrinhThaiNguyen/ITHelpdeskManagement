
using System.ComponentModel.DataAnnotations;

namespace ITHelpdesk.Application.DTOs.Users;

public class UpdateUserRoleRequest
{
    [Required]
    [RegularExpression(
        "^(ITStaff|Requester)$",
        ErrorMessage = "Role must be ITStaff or Requester.")]
    public string NewRole { get; set; } = string.Empty;

    [Required]
    [MinLength(10)]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;
}
