namespace ITHelpdeshMangament.Models.Notifications;

public class NotificationListViewModel
{
    public List<NotificationViewModel> Items { get; set; } = [];

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int UnreadCount { get; set; }

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage =>
        Items.Count == PageSize;
}