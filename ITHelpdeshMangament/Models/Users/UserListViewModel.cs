namespace ITHelpdeshMangament.Models.Users;

public class UserListViewModel
{
    public List<UserViewModel> Users { get; set; } = [];

    public string? SearchTerm { get; set; }

    public string? RoleFilter { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public bool HasPreviousPage { get; set; }

    public bool HasNextPage { get; set; }
}