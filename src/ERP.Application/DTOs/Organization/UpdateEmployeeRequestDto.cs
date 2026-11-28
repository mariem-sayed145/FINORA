namespace ERP.Application.DTOs.Organization;

public record UpdateEmployeeRequestDto(
    string? FirstName,
    string? LastName,
    string? Email,
    string? PhoneNumber,
    string? JobTitle,
    DateOnly? HireDate,
    Guid? DepartmentId,
    Guid? ManagerId,
    bool? ClearManager);