namespace ERP.Application.DTOs.Authentication;

public record ChangePasswordRequestDto(string CurrentPassword, string NewPassword);