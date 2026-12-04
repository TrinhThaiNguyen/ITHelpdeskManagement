using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.DTOs.Pagination;

namespace ITHelpdesk.Application.Interfaces.Services;

public interface IChatDirectoryService
{
    Task<PagedResponse<ChatUserResponse>> SearchUsersAsync(
        Guid currentUserId,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
