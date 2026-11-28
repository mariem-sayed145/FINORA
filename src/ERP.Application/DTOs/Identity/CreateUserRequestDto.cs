namespace ERP.Application.DTOs.Identity;

public record CreateUserRequestDto(
    string Email,
    string Password,
    Guid? EmployeeId,
    IReadOnlyList<string>? Roles);