
namespace ITHelpdesk.Application.DTOs.Auth;

public class AuthResponseDto
{
    public Guid UserId { get; set; }

    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime RefreshTokenExpiresAtUtc { get; set; }

    public string Email { get; set; } = string.Empty;

    public IList<string> Roles { get; set; } = new List<string>();

    public Guid? EmployeeId { get; set; }
}
