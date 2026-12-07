using System.Text.Json;
using ERP.Application.Abstractions.Identity;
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

namespace ERP.Infrastructure.Services.Identity;

public class RoleService : IRoleService
{
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly FinoraDbContext _context;
    private readonly IUserSecurityCache? _securityCache;
    private readonly IRefreshTokenRepository? _refreshTokenRepository;
    private readonly IAuditLogRepository? _auditLogRepository;
    private readonly ICurrentUser? _currentUser;

    public RoleService(
        RoleManager<ApplicationRole> roleManager,
        FinoraDbContext context,
        IUserSecurityCache? securityCache = null,
        IRefreshTokenRepository? refreshTokenRepository = null,
        IAuditLogRepository? auditLogRepository = null,
        ICurrentUser? currentUser = null)
    {
        _roleManager = roleManager;
        _context = context;
        _securityCache = securityCache;
        _refreshTokenRepository = refreshTokenRepository;
        _auditLogRepository = auditLogRepository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _roleManager.Roles
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var result = new List<RoleDto>();
        foreach (var role in roles)
        {
            var permissions = await GetPermissionCodesAsync(role.Id, cancellationToken);
            result.Add(MapRole(role, permissions));
        }

        return result.AsReadOnly();
    }

    public async Task<GenericResult<RoleDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return GenericResult<RoleDto>.Failure("Role not found");

        var permissions = await GetPermissionCodesAsync(role.Id, cancellationToken);
        return GenericResult<RoleDto>.Success(MapRole(role, permissions));
    }

    private static readonly string[] ProtectedAdminPermissions =
    [
        PermissionConstants.Identity.UsersRead,
        PermissionConstants.Identity.UsersCreate,
        PermissionConstants.Identity.UsersUpdate,
        PermissionConstants.Identity.UsersDeactivate,
        PermissionConstants.Identity.RolesRead,
        PermissionConstants.Identity.RolesManage,
        PermissionConstants.Identity.PermissionsRead,
        PermissionConstants.Identity.PermissionsAssign
    ];

    public async Task<GenericResult<RoleDto>> CreateAsync(
        CreateRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return GenericResult<RoleDto>.Failure("Role name is required");

        var trimmedName = request.Name.Trim();
        if (!RoleConstants.All.Contains(trimmedName, StringComparer.OrdinalIgnoreCase))
            return GenericResult<RoleDto>.Failure(
                "Creating roles beyond the 7 approved system roles is disabled pending specification approval");

        if (await _roleManager.RoleExistsAsync(trimmedName))
            return GenericResult<RoleDto>.Failure("Role already exists");

        var role = new ApplicationRole
        {
            Id = Guid.NewGuid(),
            Name = trimmedName,
            NormalizedName = trimmedName.ToUpperInvariant(),
            Description = request.Description,
            IsSystemRole = false,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
            return GenericResult<RoleDto>.Failure(
                string.Join(", ", result.Errors.Select(e => e.Description)));

        return GenericResult<RoleDto>.Success(MapRole(role, Array.Empty<string>()));
    }

    public async Task<GenericResult<RoleDto>> UpdateAsync(
        Guid id,
        UpdateRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return GenericResult<RoleDto>.Failure("Role not found");

        if (role.IsSystemRole &&
            !string.IsNullOrWhiteSpace(request.Name) &&
            !string.Equals(request.Name, role.Name, StringComparison.OrdinalIgnoreCase))
        {
            return GenericResult<RoleDto>.Failure("Cannot rename a system role");
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            var nameExists = await _roleManager.Roles
                .AnyAsync(r => r.Name == request.Name && r.Id != id, cancellationToken);

            if (nameExists)
                return GenericResult<RoleDto>.Failure("Role name already exists");

            role.Name = request.Name.Trim();
            role.NormalizedName = request.Name.Trim().ToUpperInvariant();
        }

        if (request.Description is not null)
            role.Description = request.Description;

        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
            return GenericResult<RoleDto>.Failure(
                string.Join(", ", result.Errors.Select(e => e.Description)));

        _securityCache?.InvalidateAll();

        var permissions = await GetPermissionCodesAsync(role.Id, cancellationToken);
        return GenericResult<RoleDto>.Success(MapRole(role, permissions));
    }

    public async Task<GenericResult<RoleDto>> ReplacePermissionsAsync(
        Guid id,
        AssignPermissionsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return GenericResult<RoleDto>.Failure("Role not found");

        var permissionCodes = request.PermissionCodes?
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        if (string.Equals(role.Name, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            var codeSet = permissionCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingEssential = ProtectedAdminPermissions
                .Where(p => !codeSet.Contains(p))
                .ToList();

            if (missingEssential.Count > 0)
            {
                return GenericResult<RoleDto>.Failure(
                    $"Cannot remove essential Identity administration permissions from the Admin role: {string.Join(", ", missingEssential)}");
            }
        }

        var permissions = await _context.Permissions
            .Where(p => permissionCodes.Contains(p.Code))
            .ToListAsync(cancellationToken);

        if (permissions.Count != permissionCodes.Count)
        {
            var found = permissions.Select(p => p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = permissionCodes.Where(c => !found.Contains(c));
            return GenericResult<RoleDto>.Failure(
                $"Permissions not found: {string.Join(", ", missing)}");
        }

        var existing = await _context.RolePermissions
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == role.Id)
            .ToListAsync(cancellationToken);

        var oldCodes = existing
            .Select(rp => rp.Permission.Code)
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToList();

        _context.RolePermissions.RemoveRange(existing);

        var newLinks = permissions.Select(p => new RolePermission
        {
            RoleId = role.Id,
            PermissionId = p.Id
        });

        await _context.RolePermissions.AddRangeAsync(newLinks, cancellationToken);

        if (_refreshTokenRepository is not null)
            await _refreshTokenRepository.RevokeAllForRoleAsync(role.Id, cancellationToken);

        var codes = permissions.Select(p => p.Code).OrderBy(c => c, StringComparer.Ordinal).ToList().AsReadOnly();

        if (_auditLogRepository is not null)
        {
            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = _currentUser?.UserId,
                Action = "RolePermissionsReplaced",
                EntityType = nameof(ApplicationRole),
                EntityId = role.Id.ToString(),
                OldValues = JsonSerializer.Serialize(new { permissions = oldCodes }),
                NewValues = JsonSerializer.Serialize(new { permissions = codes }),
                OccurredAt = DateTime.UtcNow
            }, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _securityCache?.InvalidateAll();

        return GenericResult<RoleDto>.Success(MapRole(role, codes));
    }

    private async Task<IReadOnlyList<string>> GetPermissionCodesAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        return await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.Permission.Code)
            .ToListAsync(cancellationToken);
    }

    private static RoleDto MapRole(ApplicationRole role, IReadOnlyList<string> permissions)
    {
        return new RoleDto(
            role.Id,
            role.Name!,
            role.Description,
            role.IsSystemRole,
            role.CreatedAt,
            permissions);
    }
}