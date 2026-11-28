namespace ERP.Application.DTOs.Identity;

public record PermissionDto(
    Guid Id,
    string Code,
    string Name,
    string Module,
    string? Description);