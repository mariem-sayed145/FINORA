using ERP.Application.Common.Results;
using ERP.Application.DTOs.Identity;

namespace ERP.Application.Services.Interfaces.Identity;

public interface IRoleService
{
    Task<IReadOnlyList<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<GenericResult<RoleDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<RoleDto>> CreateAsync(
        CreateRoleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<RoleDto>> UpdateAsync(
        Guid id,
        UpdateRoleRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<RoleDto>> ReplacePermissionsAsync(
        Guid id,
        AssignPermissionsRequestDto request,
        CancellationToken cancellationToken = default);
}