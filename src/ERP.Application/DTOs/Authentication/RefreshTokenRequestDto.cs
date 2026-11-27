namespace ERP.Application.DTOs.Authentication;

public record RefreshTokenRequestDto(string AccessToken, string RefreshToken);