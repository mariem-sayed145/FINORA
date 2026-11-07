using ERP.Application.DTOs.Identity;

namespace ERP.Application.Services.Interfaces.Identity;

public interface IPermissionService
{
    Task<IReadOnlyList<PermissionDto>> GetAllAsync(
        string? module = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PermissionDto>> GetByRoleIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);
}