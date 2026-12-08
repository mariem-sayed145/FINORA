namespace ERP.Application.Abstractions.Identity;


public sealed record UserSecurityState(
    Guid UserId,
    bool IsActive,
    bool IsLockedOut,
    bool MustChangePassword,
    Guid? EmployeeId,
    IReadOnlyList<string> Roles,
    IReadOnlySet<string> Permissions)
{
    public bool HasSingleRole => Roles.Count == 1;
    public bool HasMultipleRoles => Roles.Count > 1;
    public bool IsAdmin => Roles.Contains(RoleConstants.Admin, StringComparer.OrdinalIgnoreCase);

    public bool HasPermission(string permission) =>
        Permissions.Contains(permission);

    public bool IsInRole(string role) =>
        Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}


public interface IUserSecurityCache
{
    Task<UserSecurityState?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    void InvalidateUser(Guid userId);
    void InvalidateAll();
}
