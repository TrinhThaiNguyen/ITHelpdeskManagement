namespace ITHelpdeshMangament.Models.Chat;

public class ChatUserDto
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string? Email { get; set; }
}
