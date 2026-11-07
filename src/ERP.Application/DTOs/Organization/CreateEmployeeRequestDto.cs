namespace ERP.Application.DTOs.Organization;

public record CreateEmployeeRequestDto(
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? JobTitle,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid? ManagerId);