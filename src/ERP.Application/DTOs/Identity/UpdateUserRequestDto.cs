namespace ERP.Application.DTOs.Identity;

public record UpdateUserRequestDto(
    string? Email,
    Guid? EmployeeId,
    string? Status);