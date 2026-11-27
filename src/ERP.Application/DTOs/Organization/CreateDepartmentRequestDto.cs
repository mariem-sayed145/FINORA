namespace ERP.Application.DTOs.Organization;

public record CreateDepartmentRequestDto(
    string Code,
    string Name,
    string? Description,
    Guid? ParentDepartmentId);