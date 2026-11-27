using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Authentication;
using ERP.Application.Repositories.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Services.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPermissionChecker _permissionChecker;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ICurrentUser _currentUser;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IPermissionChecker permissionChecker,
        IRefreshTokenRepository refreshTokenRepository,
        ICurrentUser currentUser)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _permissionChecker = permissionChecker;
        _refreshTokenRepository = refreshTokenRepository;
        _currentUser = currentUser;
    }

    public async Task<GenericResult<LoginResponseDto>> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Email == request.Email && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<LoginResponseDto>.Failure("Invalid email or password");

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return GenericResult<LoginResponseDto>.Failure("Account is not active");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
            return GenericResult<LoginResponseDto>.Failure("Invalid email or password");

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _permissionChecker.GetUserPermissionsAsync(user.Id, cancellationToken);

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id, user.Email!, user.EmployeeId, roles, permissions);

        var refreshTokenId = Guid.NewGuid();

        var (refreshTokenValue, tokenHash, refreshExpiresAt) =
            _jwtTokenService.GenerateRefreshToken();

        await _refreshTokenRepository.AddAsync(
            refreshTokenId,
            user.Id,
            tokenHash,
            refreshExpiresAt,
            ipAddress,
            cancellationToken);

        user.LastLoginAt = DateTime.UtcNow;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return GenericResult<LoginResponseDto>.Failure(
                string.Join(", ", updateResult.Errors.Select(e => e.Description)));

        await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_jwtTokenService.AccessTokenExpirationMinutes);

        return GenericResult<LoginResponseDto>.Success(new LoginResponseDto(
            accessToken,
            refreshTokenValue,
            accessExpiresAt,
            refreshExpiresAt,
            MapUser(user, roles, permissions)));
    }

    public async Task<GenericResult<LoginResponseDto>> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var principal = _jwtTokenService.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal is null)
            return GenericResult<LoginResponseDto>.Failure("Invalid access token");

        var userIdClaim = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return GenericResult<LoginResponseDto>.Failure("Invalid access token");

        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<LoginResponseDto>.Failure("User not found");

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return GenericResult<LoginResponseDto>.Failure("Account is not active");

        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);
        var stored = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (stored is null ||
            stored.Value.UserId != userId ||
            stored.Value.RevokedAt != null ||
            stored.Value.ExpiresAt <= DateTime.UtcNow)
        {
            return GenericResult<LoginResponseDto>.Failure("Invalid or expired refresh token");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _permissionChecker.GetUserPermissionsAsync(user.Id, cancellationToken);

        var newAccessToken = _jwtTokenService.GenerateAccessToken(
            user.Id, user.Email!, user.EmployeeId, roles, permissions);

        var newTokenId = Guid.NewGuid();

        var (newRefreshTokenValue, newTokenHash, newRefreshExpiresAt) =
            _jwtTokenService.GenerateRefreshToken();

        // Revoke old token and link it to the new token
        await _refreshTokenRepository.RevokeAsync(
            stored.Value.Id,
            newTokenId,
            cancellationToken);

        // Add new token using the SAME ID
        await _refreshTokenRepository.AddAsync(
            newTokenId,
            user.Id,
            newTokenHash,
            newRefreshExpiresAt,
            ipAddress,
            cancellationToken);

        await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

        var accessExpiresAt = DateTime.UtcNow.AddMinutes(_jwtTokenService.AccessTokenExpirationMinutes);

        return GenericResult<LoginResponseDto>.Success(new LoginResponseDto(
            newAccessToken,
            newRefreshTokenValue,
            accessExpiresAt,
            newRefreshExpiresAt,
            MapUser(user, roles, permissions)));
    }

    public async Task<Result> LogoutAsync(
        LogoutRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue)
            return Result.Failure("User not authenticated");

        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);

        var stored = await _refreshTokenRepository.GetByTokenHashAsync(
            tokenHash,
            cancellationToken);

        if (stored is null)
            return Result.Failure("Invalid refresh token");

        if (stored.Value.UserId != _currentUser.UserId.Value)
            return Result.Failure("Invalid refresh token");

        if (stored.Value.RevokedAt is not null)
            return Result.Failure("Refresh token already revoked");

        await _refreshTokenRepository.RevokeAsync(
            stored.Value.Id,
            null,
            cancellationToken);

        await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<GenericResult<CurrentUserDto>> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue)
            return GenericResult<CurrentUserDto>.Failure("User not authenticated");

        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(
                u => u.Id == _currentUser.UserId.Value && !u.IsDeleted,
                cancellationToken);

        if (user is null)
            return GenericResult<CurrentUserDto>.Failure("User not found");

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return GenericResult<CurrentUserDto>.Failure("Account is not active");

        var roles = await _userManager.GetRolesAsync(user);
        var permissions = await _permissionChecker.GetUserPermissionsAsync(user.Id, cancellationToken);

        return GenericResult<CurrentUserDto>.Success(MapUser(user, roles, permissions));
    }

    public async Task<Result> ChangePasswordAsync(
      ChangePasswordRequestDto request,
      CancellationToken cancellationToken = default)
    {
        if (!_currentUser.UserId.HasValue)
            return Result.Failure("User not authenticated");

        var user = await _userManager.FindByIdAsync(_currentUser.UserId.Value.ToString());
        if (user is null || user.IsDeleted)
            return Result.Failure("User not found");
        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
            return Result.Failure("Account is not active");

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

        // إبطال كل Refresh Tokens بعد تغيير كلمة المرور
        await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        await _refreshTokenRepository.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    private static CurrentUserDto MapUser(
        ApplicationUser user,
        IList<string> roles,
        IReadOnlyList<string> permissions)
    {
        return new CurrentUserDto(
            user.Id,
            user.Email!,
            user.Employee is null ? null : $"{user.Employee.FirstName} {user.Employee.LastName}",
            user.EmployeeId,
            user.Status,
            roles.ToList().AsReadOnly(),
            permissions);
    }
}