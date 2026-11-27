
using ERP.Application.DTOs.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Services.Identity;

public class PermissionCatalogService : IPermissionService
{
    private readonly FinoraDbContext _context;

    public PermissionCatalogService(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PermissionDto>> GetAllAsync(
        string? module = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Permissions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(p => p.Module == module);
        }

        var items = await query
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(
                p.Id,
                p.Code,
                p.Name,
                p.Module,
                p.Description
            ))
            .ToListAsync(cancellationToken);

        return items.AsReadOnly();
    }

    public async Task<IReadOnlyList<PermissionDto>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var items = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.Permission)
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionDto(
                p.Id,
                p.Code,
                p.Name,
                p.Module,
                p.Description
            ))
            .ToListAsync(cancellationToken);

        return items.AsReadOnly();
    }
}
