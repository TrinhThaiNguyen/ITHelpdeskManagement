
using ITHelpdesk.Domain.Common;

namespace ITHelpdesk.Domain.Entities.Chat;

public class ChatMessageReceipt : BaseEntity
{
    public Guid MessageId { get; set; }

    public ChatMessage Message { get; set; } = null!;

    public Guid UserId { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public DateTime? ReadAt { get; set; }
}
