namespace ERP.Application.DTOs.Identity;

public record RoleDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemRole,
    DateTime CreatedAt,
    IReadOnlyList<string> Permissions);