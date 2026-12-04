using ITHelpdesk.Domain.Common;

namespace ITHelpdesk.Domain.Entities.Chat;

public class Conversation : BaseEntity
{
    public Guid User1Id { get; set; }

    public Guid User2Id { get; set; }

    public DateTime? LastMessageAt { get; set; }

    public ICollection<ConversationParticipant> Participants { get; set; }
        = new List<ConversationParticipant>();

    public ICollection<ChatMessage> Messages { get; set; }
        = new List<ChatMessage>();
}
