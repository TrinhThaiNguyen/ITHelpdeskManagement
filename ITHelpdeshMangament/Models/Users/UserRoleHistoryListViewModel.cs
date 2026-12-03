
namespace ITHelpdeshMangament.Models.Users;

public class UserRoleHistoryListViewModel
{
    public List<UserRoleHistoryViewModel> Items { get; set; } = [];

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}
