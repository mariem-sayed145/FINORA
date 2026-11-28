using ERP.Application.Abstractions.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Identity;

public class PermissionChecker : IPermissionChecker
{
    private readonly FinoraDbContext _context;

    public PermissionChecker(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<string>> GetUserPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var roleIds = await _context.Set<IdentityUserRole<Guid>>()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.RoleId)
            .ToListAsync(cancellationToken);

        if (roleIds.Count == 0)
            return Array.Empty<string>();

        var permissions = await _context.RolePermissions
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        return permissions.AsReadOnly();
    }
}