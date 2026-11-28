namespace ERP.Application.DTOs.Organization;

public record UpdateDepartmentRequestDto(
    string? Code,
    string? Name,
    string? Description,
    Guid? ParentDepartmentId);