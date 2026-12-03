
namespace ITHelpdesk.Domain.Entities;

public class UserRoleHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetUserId { get; set; }

    public Guid ChangedByUserId { get; set; }

    public string OldRole { get; set; } = string.Empty;

    public string NewRole { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
}
