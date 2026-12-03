
using ITHelpdesk.Application.DTOs.Pagination;
using ITHelpdesk.Application.DTOs.Users;

namespace ITHelpdesk.Application.Interfaces.Services;

public interface IUserManagementService
{
    Task<PagedResponse<UserResponse>> GetUsersAsync(
        UserListRequest request,
        CancellationToken cancellationToken = default);

    Task<UserResponse> GetUserByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task UpdateUserRoleAsync(
        Guid targetUserId,
        Guid changedByUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<UserRoleHistoryResponse>> GetUserRoleHistoryAsync(
        Guid targetUserId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
}
