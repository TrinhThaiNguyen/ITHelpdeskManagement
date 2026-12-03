
using ITHelpdesk.Application.DTOs.Pagination;
using ITHelpdesk.Application.DTOs.Users;
using ITHelpdesk.Application.Interfaces.Services;
using ITHelpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpdesk.Infrastructure.Identity;

public class UserManagementService : IUserManagementService
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public UserManagementService(
        AppDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<PagedResponse<UserResponse>> GetUsersAsync(
        UserListRequest request,
        CancellationToken cancellationToken = default)
    {
        var query =
            from user in _context.Users.AsNoTracking()
            join userRole in _context.UserRoles.AsNoTracking()
                on user.Id equals userRole.UserId into userRoles
            from userRole in userRoles.DefaultIfEmpty()
            join role in _context.Roles.AsNoTracking()
                on userRole.RoleId equals role.Id into roles
            from role in roles.DefaultIfEmpty()
            join employee in _context.Employees.AsNoTracking()
                on user.EmployeeId equals employee.Id into employees
            from employee in employees.DefaultIfEmpty()
            select new UserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName,
                PhoneNumber = user.PhoneNumber,
                Role = role != null ? role.Name ?? string.Empty : string.Empty,
                EmployeeId = user.EmployeeId,
                EmployeeName = employee != null ? employee.FullName : null,
                EmailConfirmed = user.EmailConfirmed,
                LockoutEnd = user.LockoutEnd == null
                    ? (DateTime?)null
                    : user.LockoutEnd.GetValueOrDefault().UtcDateTime,

                IsLockedOut = user.LockoutEnd.GetValueOrDefault()
                    > DateTimeOffset.UtcNow
            };

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var keyword = request.SearchTerm.Trim();

            query = query.Where(user =>
                user.Email.Contains(keyword) ||
                (user.UserName != null && user.UserName.Contains(keyword)) ||
                (user.EmployeeName != null &&
                 user.EmployeeName.Contains(keyword)));
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var role = request.Role.Trim();
            query = query.Where(user => user.Role == role);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<UserResponse>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserResponse> GetUserByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => new UserResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName,
                PhoneNumber = user.PhoneNumber,
                EmployeeId = user.EmployeeId,
                EmployeeName = _context.Employees
                    .Where(employee => employee.Id == user.EmployeeId)
                    .Select(employee => employee.FullName)
                    .FirstOrDefault(),
                EmailConfirmed = user.EmailConfirmed,
                LockoutEnd = user.LockoutEnd == null
                    ? (DateTime?)null
                    : user.LockoutEnd.GetValueOrDefault().UtcDateTime,

                IsLockedOut = user.LockoutEnd.GetValueOrDefault()
                    > DateTimeOffset.UtcNow
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user == null)
            throw new KeyNotFoundException("User not found.");

        var roles = await _userManager.GetRolesAsync(
            await _userManager.FindByIdAsync(id.ToString())
            ?? throw new KeyNotFoundException("User not found."));

        user.Role = string.Join(", ", roles);

        return user;
    }

    public async Task UpdateUserRoleAsync(
        Guid targetUserId,
        Guid changedByUserId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var newRole = request.NewRole.Trim();

        if (newRole is not ("ITStaff" or "Requester"))
            throw new ArgumentException("Role must be ITStaff or Requester.");

        if (targetUserId == changedByUserId)
            throw new ArgumentException("You cannot change your own role.");

        var targetUser = await _userManager.FindByIdAsync(
            targetUserId.ToString());

        if (targetUser == null)
            throw new KeyNotFoundException("User not found.");

        var actor = await _userManager.FindByIdAsync(
            changedByUserId.ToString());

        if (actor == null)
            throw new KeyNotFoundException("Admin account not found.");

        var currentRoles = await _userManager.GetRolesAsync(targetUser);

        if (currentRoles.Count != 1 ||
            currentRoles[0] is not ("ITStaff" or "Requester"))
        {
            throw new ArgumentException(
                "This account does not have a manageable role.");
        }

        var oldRole = currentRoles[0];

        if (oldRole == newRole)
            throw new ArgumentException("User already has this role.");

        if (newRole == "ITStaff")
        {
            if (targetUser.EmployeeId == null)
                throw new ArgumentException(
                    "User must be linked to an employee before becoming ITStaff.");

            var employeeIsActive = await _context.Employees
                .AnyAsync(
                    employee => employee.Id == targetUser.EmployeeId &&
                                employee.IsActive,
                    cancellationToken);

            if (!employeeIsActive)
                throw new ArgumentException(
                    "The linked employee does not exist or is inactive.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var removeResult = await _userManager.RemoveFromRoleAsync(
                targetUser, oldRole);

            if (!removeResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", removeResult.Errors.Select(e => e.Description)));

            var addResult = await _userManager.AddToRoleAsync(
                targetUser, newRole);

            if (!addResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", addResult.Errors.Select(e => e.Description)));

            targetUser.RoleVersion++;

            var updateResult = await _userManager.UpdateAsync(targetUser);

            if (!updateResult.Succeeded)
                throw new InvalidOperationException(
                    string.Join("; ", updateResult.Errors.Select(e => e.Description)));

            _context.UserRoleHistories.Add(new Domain.Entities.UserRoleHistory
            {
                TargetUserId = targetUser.Id,
                ChangedByUserId = changedByUserId,
                OldRole = oldRole,
                NewRole = newRole,
                Reason = request.Reason.Trim(),
                ChangedAtUtc = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<PagedResponse<UserRoleHistoryResponse>>
        GetUserRoleHistoryAsync(
            Guid targetUserId,
            int pageNumber = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || pageSize < 1 || pageSize > 100)
            throw new ArgumentException("Invalid pagination parameters.");

        var targetExists = await _context.Users
            .AnyAsync(user => user.Id == targetUserId, cancellationToken);

        if (!targetExists)
            throw new KeyNotFoundException("User not found.");

        var query =
            from history in _context.UserRoleHistories.AsNoTracking()
            join target in _context.Users.AsNoTracking()
                on history.TargetUserId equals target.Id
            join actor in _context.Users.AsNoTracking()
                on history.ChangedByUserId equals actor.Id
            where history.TargetUserId == targetUserId
            orderby history.ChangedAtUtc descending
            select new UserRoleHistoryResponse
            {
                Id = history.Id,
                TargetUserId = history.TargetUserId,
                TargetUserEmail = target.Email ?? string.Empty,
                ChangedByUserId = history.ChangedByUserId,
                ChangedByEmail = actor.Email ?? string.Empty,
                OldRole = history.OldRole,
                NewRole = history.NewRole,
                Reason = history.Reason,
                ChangedAtUtc = history.ChangedAtUtc
            };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<UserRoleHistoryResponse>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
