
namespace ITHelpdeshMangament.Models.Users;

public class UserDetailsViewModel
{
    public UserViewModel User { get; set; } = new();

    public UserRoleHistoryListViewModel RoleHistory { get; set; } = new();
}
