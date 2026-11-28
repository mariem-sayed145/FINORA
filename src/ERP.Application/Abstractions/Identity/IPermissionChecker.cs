namespace ERP.Application.Abstractions.Identity;

public interface IPermissionChecker
{
    Task<IReadOnlyList<string>> GetUserPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}