namespace ERP.Application.DTOs.Organization;

public record DepartmentTreeDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<DepartmentTreeDto> Children);