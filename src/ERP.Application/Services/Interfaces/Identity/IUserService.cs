using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Identity;

namespace ERP.Application.Services.Interfaces.Identity;

public interface IUserService
{
    Task<PaginatedList<UserDto>> GetAllAsync(
        GetUsersQueryDto query,
        CancellationToken cancellationToken = default);

    Task<GenericResult<UserDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<UserDto>> CreateAsync(
        CreateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<UserDto>> UpdateAsync(
        Guid id,
        UpdateUserRequestDto request,
        CancellationToken cancellationToken = default);

    Task<Result> DeactivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Result> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<GenericResult<UserDto>> AssignRolesAsync(
        Guid id,
        AssignRolesRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>Removes one assigned role while ensuring the user retains an authorized role.</summary>
    Task<Result> RemoveRoleAsync(Guid userId, Guid roleId, CancellationToken cancellationToken = default);

    Task<GenericResult<IReadOnlyList<string>>> GetUserRolesAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
