namespace ERP.Application.DTOs.Authentication;

public record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    DateTime RefreshTokenExpiresAt,
    CurrentUserDto User);