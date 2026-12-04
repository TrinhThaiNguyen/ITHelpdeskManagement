
namespace ITHelpdeshMangament.Models.Chat;

public class ChatViewModel
{
    public IReadOnlyList<ConversationDto> Conversations { get; set; } = [];

    public IReadOnlyList<ChatMessageDto> Messages { get; set; } = [];

    public Guid? SelectedConversationId { get; set; }

    public Guid CurrentUserId { get; set; }

    public string? NewMessage { get; set; }

    public int MessagePageNumber { get; set; } = 1;

    public int MessageTotalPages { get; set; }

    public bool HasPreviousMessages { get; set; }

    public bool HasNextMessages { get; set; }
}
