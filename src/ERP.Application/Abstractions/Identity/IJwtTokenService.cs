using System.Security.Claims;

namespace ERP.Application.Abstractions.Identity;

public interface IJwtTokenService
{
    string GenerateAccessToken(
        Guid userId,
        string email,
        Guid? employeeId,
        IEnumerable<string> roles,
        IEnumerable<string> permissions,
        bool mustChangePassword = false);

    (string Token, string TokenHash, DateTime ExpiresAt) GenerateRefreshToken();

    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);

    string HashToken(string token);

    int AccessTokenExpirationMinutes { get; }
}