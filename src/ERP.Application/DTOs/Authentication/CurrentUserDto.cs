namespace ERP.Application.DTOs.Authentication;

public record CurrentUserDto(
    Guid Id,
    string Email,
    string? FullName,
    Guid? EmployeeId,
    string Status,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    bool MustChangePassword = false);