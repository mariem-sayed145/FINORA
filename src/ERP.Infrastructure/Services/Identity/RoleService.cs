using ERP.Application.Common.Results;
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Services.Identity;

public class RoleService : IRoleService
{
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly FinoraDbContext _context;

    public RoleService(RoleManager<ApplicationRole> roleManager, FinoraDbContext context)
    {
        _roleManager = roleManager;
        _context = context;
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

    public async Task<GenericResult<RoleDto>> CreateAsync(
        CreateRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return GenericResult<RoleDto>.Failure("Role name is required");

        if (await _roleManager.RoleExistsAsync(request.Name))
            return GenericResult<RoleDto>.Failure("Role already exists");

        var role = new ApplicationRole
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            NormalizedName = request.Name.Trim().ToUpperInvariant(),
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
            .Where(rp => rp.RoleId == role.Id)
            .ToListAsync(cancellationToken);

        _context.RolePermissions.RemoveRange(existing);

        var newLinks = permissions.Select(p => new RolePermission
        {
            RoleId = role.Id,
            PermissionId = p.Id
        });

        await _context.RolePermissions.AddRangeAsync(newLinks, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var codes = permissions.Select(p => p.Code).ToList().AsReadOnly();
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