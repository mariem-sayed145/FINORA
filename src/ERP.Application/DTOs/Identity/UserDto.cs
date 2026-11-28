namespace ERP.Application.DTOs.Identity;

public record UserDto(
    Guid Id,
    string Email,
    string? UserName,
    string Status,
    Guid? EmployeeId,
    string? EmployeeName,
    DateTime? LastLoginAt,
    DateTime CreatedAt,
    IReadOnlyList<string> Roles);