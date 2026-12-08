using System.Data;
using System.Text.Json;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Identity;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Domain.Entities.Audit;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace ERP.Infrastructure.Services.Identity;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly FinoraDbContext _context;
    private readonly IRefreshTokenRepository? _refreshTokenRepository;
    private readonly IUserSecurityCache? _securityCache;
    private readonly IAuditLogRepository? _auditLogRepository;
    private readonly ICurrentUser? _currentUser;
    private readonly INotificationServices? _notificationServices;
    private readonly ILogger<UserService>? _logger;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        FinoraDbContext context,
        IRefreshTokenRepository? refreshTokenRepository = null,
        IUserSecurityCache? securityCache = null,
        IAuditLogRepository? auditLogRepository = null,
        ICurrentUser? currentUser = null,
        INotificationServices? notificationServices = null,
        ILogger<UserService>? logger = null)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _refreshTokenRepository = refreshTokenRepository;
        _securityCache = securityCache;
        _auditLogRepository = auditLogRepository;
        _currentUser = currentUser;
        _notificationServices = notificationServices;
        _logger = logger;
    }

    public async Task<PaginatedList<UserDto>> GetAllAsync(
        GetUsersQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 100);

        var usersQuery = _userManager.Users
            .Include(u => u.Employee)
            .Where(u => !u.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            usersQuery = usersQuery.Where(u =>
                (u.Email != null && u.Email.Contains(search)) ||
                (u.UserName != null && u.UserName.Contains(search)) ||
                (u.Employee != null &&
                 (u.Employee.FirstName + " " + u.Employee.LastName).Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
            usersQuery = usersQuery.Where(u => u.Status == query.Status);

        // فلترة Role من قاعدة البيانات قبل Pagination
        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleName = query.Role.Trim().ToUpperInvariant();

            var role = await _roleManager.FindByNameAsync(query.Role.Trim());

            if (role is null)
            {
                usersQuery = usersQuery.Where(u => false);
            }
            else
            {
                usersQuery = usersQuery.Where(u =>
                    _context.Set<IdentityUserRole<Guid>>()
                        .Any(ur => ur.UserId == u.Id && ur.RoleId == role.Id));
            }
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);

        var users = await usersQuery
    .OrderByDescending(u => u.CreatedAt)
    .ThenBy(u => u.Id)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync(cancellationToken);

        var userIds = users.Select(u => u.Id).ToList();


        var userRoles = await (
    from ur in _context.Set<IdentityUserRole<Guid>>()
    join r in _roleManager.Roles on ur.RoleId equals r.Id
    where userIds.Contains(ur.UserId)
    select new
    {
        ur.UserId,
        RoleName = r.Name!
    }
).ToListAsync(cancellationToken);

        var rolesByUser = userRoles
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IList<string>)g.Select(x => x.RoleName).ToList());

        var items = users.Select(u =>
        {
            rolesByUser.TryGetValue(u.Id, out var roles);
            return MapUser(u, roles ?? new List<string>());
        }).ToList();

        return new PaginatedList<UserDto>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<GenericResult<UserDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<UserDto>.Failure("User not found");

        var roles = await _userManager.GetRolesAsync(user);
        return GenericResult<UserDto>.Success(MapUser(user, roles));
    }

    public async Task<GenericResult<UserDto>> CreateAsync(
        CreateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return GenericResult<UserDto>.Failure("Email already exists");

        if (request.Roles is null || request.Roles.Count != 1 || string.IsNullOrWhiteSpace(request.Roles[0]))
            return GenericResult<UserDto>.Failure("Exactly one role must be assigned to a user");

        var requestedRoleName = request.Roles[0].Trim();
        var canonicalRoleEntity = await _roleManager.FindByNameAsync(requestedRoleName);
        if (canonicalRoleEntity is null || canonicalRoleEntity.Name is null)
            return GenericResult<UserDto>.Failure($"Role '{requestedRoleName}' not found");

        if (!RoleConstants.All.Contains(canonicalRoleEntity.Name, StringComparer.OrdinalIgnoreCase))
            return GenericResult<UserDto>.Failure($"Role '{canonicalRoleEntity.Name}' is not an approved system role");

        // 2) تحقق من Employee
        if (request.EmployeeId.HasValue)
        {
            var employee = await _context.Employees
                .FirstOrDefaultAsync(
                    e => e.Id == request.EmployeeId.Value && !e.IsDeleted,
                    cancellationToken);

            if (employee is null)
                return GenericResult<UserDto>.Failure("Employee not found");

            if (!employee.IsActive)
                return GenericResult<UserDto>.Failure("Cannot link user to inactive employee");

            var employeeLinked = await _userManager.Users
                .AnyAsync(
                    u => u.EmployeeId == request.EmployeeId.Value && !u.IsDeleted,
                    cancellationToken);

            if (employeeLinked)
                return GenericResult<UserDto>.Failure("Employee already has a user account");
        }

        // 3) Create account with temporary password requiring change on first login
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            EmployeeId = request.EmployeeId,
            Status = "Active",
            MustChangePassword = true,
            LockoutEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return GenericResult<UserDto>.Failure(
                string.Join(", ", createResult.Errors.Select(e => e.Description)));

        var roleResult = await _userManager.AddToRoleAsync(user, canonicalRoleEntity.Name);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return GenericResult<UserDto>.Failure(
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }

        var roles = await _userManager.GetRolesAsync(user);
        await _context.Entry(user).Reference(u => u.Employee).LoadAsync(cancellationToken);

        await TryWriteAuditAsync("UserCreated", user.Id.ToString(), null,
            new { user.Email, user.EmployeeId, role = roles.FirstOrDefault(), user.MustChangePassword }, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return GenericResult<UserDto>.Success(MapUser(user, roles));
    }

    public async Task<GenericResult<UserDto>> UpdateAsync(
        Guid id,
        UpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<UserDto>.Failure("User not found");
        var employeeChanged = request.EmployeeId.HasValue
                       && request.EmployeeId != user.EmployeeId;

        if (!string.IsNullOrWhiteSpace(request.Email) &&
            !string.Equals(request.Email, user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _userManager.SetEmailAsync(user, request.Email);
            if (!emailResult.Succeeded)
                return GenericResult<UserDto>.Failure(
                    string.Join(", ", emailResult.Errors.Select(e => e.Description)));

            var userNameResult = await _userManager.SetUserNameAsync(user, request.Email);
            if (!userNameResult.Succeeded)
                return GenericResult<UserDto>.Failure(
                    string.Join(", ", userNameResult.Errors.Select(e => e.Description)));
        }

        if (request.EmployeeId.HasValue && request.EmployeeId != user.EmployeeId)
        {
            var employee = await _context.Employees
                .FirstOrDefaultAsync(
                    e => e.Id == request.EmployeeId.Value && !e.IsDeleted,
                    cancellationToken);

            if (employee is null)
                return GenericResult<UserDto>.Failure("Employee not found");

            if (!employee.IsActive)
                return GenericResult<UserDto>.Failure("Cannot link user to inactive employee");

            var employeeLinked = await _userManager.Users
                .AnyAsync(
                    u => u.EmployeeId == request.EmployeeId.Value
                         && u.Id != id
                         && !u.IsDeleted,
                    cancellationToken);

            if (employeeLinked)
                return GenericResult<UserDto>.Failure("Employee already has a user account");

            user.EmployeeId = request.EmployeeId;
        }

        await using var tx = await BeginSerializableTransactionAsync(cancellationToken);

        var oldStatus = user.Status;
        string? validatedTargetStatus = null;
        var statusDeactivated = false;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var allowed = new[] { "Active", "Inactive", "Locked" };
            if (!allowed.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            {
                if (tx is not null)
                    await tx.RollbackAsync(cancellationToken);
                return GenericResult<UserDto>.Failure("Status must be Active, Inactive, or Locked");
            }

            validatedTargetStatus = allowed.First(a => string.Equals(a, request.Status, StringComparison.OrdinalIgnoreCase));
            statusDeactivated = !string.Equals(validatedTargetStatus, "Active", StringComparison.OrdinalIgnoreCase);

            if (statusDeactivated && string.Equals(oldStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                var rolesForAdminCheck = await _userManager.GetRolesAsync(user);
                if (rolesForAdminCheck.Contains(RoleConstants.Admin, StringComparer.OrdinalIgnoreCase) &&
                    !await HasOtherActiveAdminAsync(id, cancellationToken))
                {
                    if (tx is not null)
                        await tx.RollbackAsync(cancellationToken);

                    return GenericResult<UserDto>.Failure("Cannot deactivate or lock the last active Admin");
                }
            }

            user.Status = validatedTargetStatus;
            if (string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                user.LockoutEnd = null;
                user.AccessFailedCount = 0;
            }
        }

        user.ModifiedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            if (tx is not null)
                await tx.RollbackAsync(cancellationToken);

            return GenericResult<UserDto>.Failure(
                string.Join(", ", updateResult.Errors.Select(e => e.Description)));
        }

        if (statusDeactivated && _refreshTokenRepository is not null)
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);

        if (!string.Equals(oldStatus, user.Status, StringComparison.OrdinalIgnoreCase))
        {
            var auditAction = user.Status switch
            {
                "Inactive" => "UserDeactivated",
                "Locked" => "UserLocked",
                _ => "UserUpdated"
            };
            await TryWriteAuditAsync(auditAction, user.Id.ToString(),
                new { Status = oldStatus }, new { Status = user.Status }, cancellationToken);
        }

        await PersistChangesAsync(cancellationToken);

        if (tx is not null)
            await tx.CommitAsync(cancellationToken);

        _securityCache?.InvalidateUser(user.Id);

        var roles = await _userManager.GetRolesAsync(user);

        if (employeeChanged)
        {
            _context.Entry(user).Reference(u => u.Employee).IsLoaded = false;

            await _context.Entry(user)
                .Reference(u => u.Employee)
                .LoadAsync(cancellationToken);
        }

        return GenericResult<UserDto>.Success(MapUser(user, roles));
    }

    public async Task<Result> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || user.IsDeleted)
            return Result.Failure("User not found");

        if (string.Equals(user.Status, "Inactive", StringComparison.OrdinalIgnoreCase))
            return Result.Failure("User is already inactive");

       
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains(RoleConstants.Admin, StringComparer.OrdinalIgnoreCase))
        {
            if (!await HasOtherActiveAdminAsync(id, cancellationToken))
                return Result.Failure("Cannot deactivate the last active Admin");
        }

        user.Status = "Inactive";
        user.ModifiedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

        if (_refreshTokenRepository is not null)
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);

        await TryWriteAuditAsync("UserDeactivated", user.Id.ToString(),
            new { Status = "Active" }, new { Status = "Inactive" }, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        _securityCache?.InvalidateUser(user.Id);

        return Result.Success;
    }

    public async Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || user.IsDeleted)
            return Result.Failure("User not found");

        if (string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            && !(user.LockoutEnd > DateTimeOffset.UtcNow))
            return Result.Failure("User is already active");

        var oldStatus = user.Status;
        user.Status = "Active";
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        user.ModifiedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

        await TryWriteAuditAsync("UserActivated", user.Id.ToString(),
            new { Status = oldStatus }, new { Status = "Active" }, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        _securityCache?.InvalidateUser(user.Id);

        return Result.Success;
    }

    public async Task<GenericResult<UserDto>> AssignRolesAsync(
        Guid id,
        AssignRolesRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<UserDto>.Failure("User not found");

        if (request.Roles is null || request.Roles.Count != 1 || string.IsNullOrWhiteSpace(request.Roles[0]))
            return GenericResult<UserDto>.Failure("Exactly one role must be assigned to a user");

        var targetRoleName = request.Roles[0].Trim();
        var targetRole = await _roleManager.FindByNameAsync(targetRoleName);
        if (targetRole is null || targetRole.Name is null)
            return GenericResult<UserDto>.Failure($"Role '{targetRoleName}' not found");

        if (!RoleConstants.All.Contains(targetRole.Name, StringComparer.OrdinalIgnoreCase))
            return GenericResult<UserDto>.Failure($"Role '{targetRole.Name}' is not an approved system role");

        await using var tx = await BeginSerializableTransactionAsync(cancellationToken);

        var currentRoles = (await _userManager.GetRolesAsync(user)).ToList();
        var isCurrentlyAdmin = currentRoles.Contains(RoleConstants.Admin, StringComparer.OrdinalIgnoreCase);
        var willRemainAdmin = string.Equals(targetRole.Name, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase);

        if (isCurrentlyAdmin && !willRemainAdmin && !await HasOtherActiveAdminAsync(id, cancellationToken))
        {
            if (tx is not null)
                await tx.RollbackAsync(cancellationToken);

            return GenericResult<UserDto>.Failure("Cannot remove Admin role from the last active Admin");
        }

        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                if (tx is not null)
                    await tx.RollbackAsync(cancellationToken);

                return GenericResult<UserDto>.Failure(
                    string.Join(", ", removeResult.Errors.Select(e => e.Description)));
            }
        }

        IdentityResult addResult;
        try
        {
            addResult = await _userManager.AddToRoleAsync(user, targetRole.Name);
        }
        catch
        {
            if (tx is not null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            else if (currentRoles.Count > 0)
            {
                await _userManager.AddToRolesAsync(user, currentRoles);
            }

            throw;
        }

        if (!addResult.Succeeded)
        {
            if (tx is not null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            else if (currentRoles.Count > 0)
            {
                // Compensate on non-relational stores so the user is never left with zero roles.
                await _userManager.AddToRolesAsync(user, currentRoles);
            }

            return GenericResult<UserDto>.Failure(
                string.Join(", ", addResult.Errors.Select(e => e.Description)));
        }

        if (_refreshTokenRepository is not null)
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);

        await TryWriteAuditAsync("UserRoleChanged", user.Id.ToString(),
            new { Roles = currentRoles },
            new { Roles = new[] { targetRole.Name } },
            cancellationToken);
        await PersistChangesAsync(cancellationToken);

        if (tx is not null)
            await tx.CommitAsync(cancellationToken);

        _securityCache?.InvalidateUser(user.Id);
        await TryNotifyRoleChangeAsync(user, currentRoles, [targetRole.Name], cancellationToken);

        var roles = await _userManager.GetRolesAsync(user);
        return GenericResult<UserDto>.Success(MapUser(user, roles));
    }

    public async Task<Result> RemoveRoleAsync(
        Guid userId, Guid roleId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.Id == userId && !candidate.IsDeleted, cancellationToken);
        if (user is null)
            return Result.Failure("User not found");

        var role = await _roleManager.FindByIdAsync(roleId.ToString());
        if (role?.Name is null)
            return Result.Failure("Role not found");

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        if (!roles.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return Result.Failure("User role not found");
        }

        if (roles.Count <= 1)
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return Result.Failure("Cannot remove the only assigned role");
        }

        if (string.Equals(role.Name, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
            !await HasOtherActiveAdminAsync(userId, cancellationToken))
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return Result.Failure("Cannot remove Admin role from the last active Admin");
        }

        var removeResult = await _userManager.RemoveFromRoleAsync(user, role.Name);
        if (!removeResult.Succeeded)
        {
            if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            return Result.Failure(string.Join(", ", removeResult.Errors.Select(error => error.Description)));
        }

        if (_refreshTokenRepository is not null)
            await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);

        var remainingRoles = roles.Where(name => !string.Equals(name, role.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
        await TryWriteAuditAsync("UserRoleRemoved", user.Id.ToString(),
            new { Roles = roles }, new { Roles = remainingRoles }, cancellationToken);
        await PersistChangesAsync(cancellationToken);

        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);

        _securityCache?.InvalidateUser(user.Id);
        await TryNotifyRoleChangeAsync(user, roles, remainingRoles, cancellationToken);
        return Result.Success;
    }

    private async Task TryNotifyRoleChangeAsync(
        ApplicationUser changedUser, IReadOnlyCollection<string> oldRoles,
        IReadOnlyCollection<string> newRoles, CancellationToken cancellationToken)
    {
        if (_notificationServices is null)
            return;

        try
        {
            var administrators = await _userManager.GetUsersInRoleAsync(RoleConstants.Admin);
            var recipients = administrators
                .Where(user => !user.IsDeleted && string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
                .Select(user => user.Id)
                .Append(changedUser.Id)
                .Distinct()
                .ToArray();
            await _notificationServices.CreateAndPublishAsync(
                "PermissionChanged",
                "User roles changed",
                $"The assigned roles changed from [{string.Join(", ", oldRoles)}] to [{string.Join(", ", newRoles)}].",
                nameof(ApplicationUser),
                changedUser.Id,
                recipients,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger?.LogWarning(exception, "Role-change notification could not be persisted for user {UserId}.", changedUser.Id);
        }
    }

    protected virtual async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken)
    {
        return _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
    }

    protected virtual Task PersistChangesAsync(CancellationToken cancellationToken) =>
        _context.SaveChangesAsync(cancellationToken);

    private async Task<bool> HasOtherActiveAdminAsync(Guid excludedUserId, CancellationToken cancellationToken)
    {
        var adminUsers = await _userManager.GetUsersInRoleAsync(RoleConstants.Admin);
        return adminUsers.Any(u =>
            !u.IsDeleted &&
            string.Equals(u.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
            u.Id != excludedUserId);
    }

    private async Task TryWriteAuditAsync(
        string action,
        string entityId,
        object? oldValues,
        object? newValues,
        CancellationToken cancellationToken)
    {
        if (_auditLogRepository is null)
            return;

        await _auditLogRepository.AddAsync(new AuditLog
        {
            ActorId = _currentUser?.UserId,
            Action = action,
            EntityType = nameof(ApplicationUser),
            EntityId = entityId,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
    }

    public async Task<GenericResult<IReadOnlyList<string>>> GetUserRolesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || user.IsDeleted)
            return GenericResult<IReadOnlyList<string>>.Failure("User not found");

        var roles = await _userManager.GetRolesAsync(user);
        return GenericResult<IReadOnlyList<string>>.Success(roles.ToList().AsReadOnly());
    }

    private static UserDto MapUser(ApplicationUser user, IList<string> roles)
    {
        return new UserDto(
            user.Id,
            user.Email!,
            user.UserName,
            user.Status,
            user.EmployeeId,
            user.Employee is null ? null : $"{user.Employee.FirstName} {user.Employee.LastName}",
            user.LastLoginAt,
            user.CreatedAt,
            roles.ToList().AsReadOnly());
    }
}
