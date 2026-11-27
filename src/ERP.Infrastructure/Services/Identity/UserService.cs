using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Services.Identity;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly FinoraDbContext _context;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        FinoraDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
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

        // 1) تحقق من الـ Roles أولًا
        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        foreach (var roleName in requestedRoles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
                return GenericResult<UserDto>.Failure($"Role '{roleName}' not found");
        }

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

        // 3) إنشاء المستخدم بعد نجاح التحقق
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            EmployeeId = request.EmployeeId,
            Status = "Active",
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return GenericResult<UserDto>.Failure(
                string.Join(", ", createResult.Errors.Select(e => e.Description)));

        if (requestedRoles.Count > 0)
        {
            var roleResult = await _userManager.AddToRolesAsync(user, requestedRoles);
            if (!roleResult.Succeeded)
            {
                // rollback بسيط: احذف المستخدم لو إضافة الأدوار فشلت
                await _userManager.DeleteAsync(user);
                return GenericResult<UserDto>.Failure(
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        var roles = await _userManager.GetRolesAsync(user);
        await _context.Entry(user).Reference(u => u.Employee).LoadAsync(cancellationToken);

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

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var allowed = new[] { "Active", "Inactive", "Locked" };
            if (!allowed.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
                return GenericResult<UserDto>.Failure("Status must be Active, Inactive, or Locked");

            user.Status = request.Status;
        }

        user.ModifiedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return GenericResult<UserDto>.Failure(
                string.Join(", ", updateResult.Errors.Select(e => e.Description)));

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
        if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
        {
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var activeAdmins = adminUsers.Count(u =>
                !u.IsDeleted &&
                string.Equals(u.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
                u.Id != id);

            if (activeAdmins == 0)
                return Result.Failure("Cannot deactivate the last active Admin");
        }

        user.Status = "Inactive";
        user.ModifiedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

        return Result.Success;
    }

    public async Task<Result> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || user.IsDeleted)
            return Result.Failure("User not found");

        if (string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return Result.Failure("User is already active");

        user.Status = "Active";
        user.ModifiedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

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

        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        if (requestedRoles.Count == 0)
            return GenericResult<UserDto>.Failure("At least one role is required");

        foreach (var roleName in requestedRoles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
                return GenericResult<UserDto>.Failure($"Role '{roleName}' not found");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var isCurrentlyAdmin = currentRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);
        var willRemainAdmin = requestedRoles.Contains("Admin", StringComparer.OrdinalIgnoreCase);

        // حماية آخر Admin نشط
        if (isCurrentlyAdmin && !willRemainAdmin)
        {
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var otherActiveAdmins = adminUsers.Count(u =>
                !u.IsDeleted &&
                string.Equals(u.Status, "Active", StringComparison.OrdinalIgnoreCase) &&
                u.Id != id);

            if (otherActiveAdmins == 0)
                return GenericResult<UserDto>.Failure("Cannot remove Admin role from the last active Admin");
        }

        var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded)
            return GenericResult<UserDto>.Failure(
                string.Join(", ", removeResult.Errors.Select(e => e.Description)));

        var addResult = await _userManager.AddToRolesAsync(user, requestedRoles);
        if (!addResult.Succeeded)
            return GenericResult<UserDto>.Failure(
                string.Join(", ", addResult.Errors.Select(e => e.Description)));

        var roles = await _userManager.GetRolesAsync(user);
        return GenericResult<UserDto>.Success(MapUser(user, roles));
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