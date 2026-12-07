namespace ERP.Application.Abstractions.Identity;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? EmployeeId { get; }
    string? Email { get; }
    IReadOnlyList<string> Roles { get; }
    IReadOnlyList<string> Permissions { get; }
    bool IsAuthenticated { get; }
    bool MustChangePassword { get; }
    bool HasPermission(string permission);
    bool IsInRole(string role);
}