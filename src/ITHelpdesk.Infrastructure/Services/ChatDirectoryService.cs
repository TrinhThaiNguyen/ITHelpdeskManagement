using ITHelpdesk.Application.DTOs.Chat;
using ITHelpdesk.Application.DTOs.Pagination;
using ITHelpdesk.Application.Interfaces.Services;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ITHelpdesk.Infrastructure.Services;

public class ChatDirectoryService : IChatDirectoryService
{
    private readonly AppDbContext _context;

    public ChatDirectoryService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResponse<ChatUserResponse>> SearchUsersAsync(
        Guid currentUserId,
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Invalid current user.");

        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Invalid pagination parameters.");

        searchTerm = searchTerm?.Trim();

        if (searchTerm?.Length > 100)
            throw new ArgumentException("Search term cannot exceed 100 characters.");

        var query =
            from user in _context.Users.AsNoTracking()
            join employee in _context.Employees.AsNoTracking()
                on user.EmployeeId equals employee.Id into employeeGroup
            from employee in employeeGroup.DefaultIfEmpty()
            where user.Id != currentUserId
                  && (!user.LockoutEnd.HasValue ||
                      user.LockoutEnd.Value <= DateTimeOffset.UtcNow)
                  && (user.EmployeeId == null ||
                      (employee != null && employee.IsActive))
            select new
            {
                user.Id,
                user.Email,
                user.UserName,
                EmployeeName = employee != null
                    ? employee.FullName
                    : null
            };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(user =>
                (user.EmployeeName != null &&
                 user.EmployeeName.Contains(searchTerm)) ||
                (user.UserName != null &&
                 user.UserName.Contains(searchTerm)) ||
                (user.Email != null &&
                 user.Email.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(user => user.EmployeeName ?? user.UserName ?? user.Email)
            .ThenBy(user => user.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new ChatUserResponse
            {
                UserId = user.Id,
                DisplayName = !string.IsNullOrWhiteSpace(user.EmployeeName)
                    ? user.EmployeeName
                    : user.UserName ?? user.Email ?? "Unknown user",
                Email = user.Email
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<ChatUserResponse>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
