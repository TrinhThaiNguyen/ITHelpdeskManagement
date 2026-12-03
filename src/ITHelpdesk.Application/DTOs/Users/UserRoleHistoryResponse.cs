
namespace ITHelpdesk.Application.DTOs.Users;

public class UserRoleHistoryResponse
{
    public Guid Id { get; set; }

    public Guid TargetUserId { get; set; }

    public string TargetUserEmail { get; set; } = string.Empty;

    public Guid ChangedByUserId { get; set; }

    public string ChangedByEmail { get; set; } = string.Empty;

    public string OldRole { get; set; } = string.Empty;

    public string NewRole { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public DateTime ChangedAtUtc { get; set; }
}
