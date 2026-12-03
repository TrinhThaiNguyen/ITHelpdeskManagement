
namespace ITHelpdesk.Application.DTOs.Users;

public class UserResponse
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public string? PhoneNumber { get; set; }

    public string Role { get; set; } = string.Empty;

    public Guid? EmployeeId { get; set; }

    public string? EmployeeName { get; set; }

    public bool EmailConfirmed { get; set; }

    public bool IsLockedOut { get; set; }

    public DateTime? LockoutEnd { get; set; }
}
