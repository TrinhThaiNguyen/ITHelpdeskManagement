
using System.ComponentModel.DataAnnotations;

namespace ITHelpdesk.Application.DTOs.Users;

public class UserListRequest
{
    [MaxLength(100)]
    public string? SearchTerm { get; set; }

    [MaxLength(50)]
    public string? Role { get; set; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
