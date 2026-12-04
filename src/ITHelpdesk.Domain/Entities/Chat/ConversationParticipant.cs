using ITHelpdesk.Domain.Common;

namespace ITHelpdesk.Domain.Entities.Chat;

public class ConversationParticipant : BaseEntity
{
    public Guid ConversationId { get; set; }

    public Conversation Conversation { get; set; } = null!;

    public Guid UserId { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastReadAt { get; set; }
}
