namespace ERP.Application.DTOs.Organization;

public record DepartmentDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? ParentDepartmentId,
    string? ParentDepartmentName,
    bool IsActive,
    DateTime CreatedAt);