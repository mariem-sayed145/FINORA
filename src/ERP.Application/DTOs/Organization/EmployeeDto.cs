namespace ERP.Application.DTOs.Organization;

public record EmployeeDto(
    Guid Id,
    string EmployeeNumber,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? JobTitle,
    DateOnly HireDate,
    Guid DepartmentId,
    string? DepartmentName,
    Guid? ManagerId,
    string? ManagerName,
    bool IsActive,
    DateTime CreatedAt);