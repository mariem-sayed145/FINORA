namespace ERP.Application.DTOs.Identity;

public record AssignRolesRequestDto(IReadOnlyList<string> Roles);