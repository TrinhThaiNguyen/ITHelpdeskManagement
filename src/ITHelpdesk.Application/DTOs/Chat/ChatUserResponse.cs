namespace ITHelpdesk.Application.DTOs.Chat;

public class ChatUserResponse
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? Email { get; set; }
}
