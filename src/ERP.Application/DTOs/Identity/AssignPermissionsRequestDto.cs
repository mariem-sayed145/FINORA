namespace ERP.Application.DTOs.Identity;

public record AssignPermissionsRequestDto(IReadOnlyList<string> PermissionCodes);