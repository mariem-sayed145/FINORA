using System.Security.Claims;
using System.Text.Json;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Authentication;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Identity;
using ERP.Application.Services.Interfaces.Identity;
using ERP.Domain.Entities.Audit;
using ERP.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Services.Identity;

public class AuthService : IAuthService
{
    private const string GenericLoginFailureMessage = "Invalid email or password";
    private const string InvalidRefreshMessage = "Invalid or expired refresh token";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPermissionChecker _permissionChecker;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogRepository? _auditLogRepository;
    private readonly IUserSecurityCache? _securityCache;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IPermissionChecker permissionChecker,
        IRefreshTokenRepository refreshTokenRepository,
        ICurrentUser currentUser,
        IAuditLogRepository? auditLogRepository = null,
        IUserSecurityCache? securityCache = null)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _permissionChecker = permissionChecker;
        _refreshTokenRepository = refreshTokenRepository;
        _currentUser = currentUser;
        _auditLogRepository = auditLogRepository;
        _securityCache = securityCache;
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
            return GenericResult<LoginResponseDto>.Failure(GenericLoginFailureMessage);

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            || await _userManager.IsLockedOutAsync(user))
        {
            await TryWriteAuditAsync(user.Id, "LoginFailed", user.Id.ToString(),
                null, new { reason = "InactiveOrLocked" }, cancellationToken);
            if (_auditLogRepository is not null)
                await _auditLogRepository.SaveChangesAsync(cancellationToken);
            return GenericResult<LoginResponseDto>.Failure(GenericLoginFailureMessage);
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            if (user.LockoutEnabled)
                await _userManager.AccessFailedAsync(user);

            var lockedNow = await _userManager.IsLockedOutAsync(user);
            await TryWriteAuditAsync(user.Id, lockedNow ? "AccountLockedOut" : "LoginFailed",
                user.Id.ToString(), null, new { lockedNow }, cancellationToken);

            if (lockedNow)
            {
                await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
                _securityCache?.InvalidateUser(user.Id);
            }

            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
            return GenericResult<LoginResponseDto>.Failure(GenericLoginFailureMessage);
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count != 1)
        {
            await TryWriteAuditAsync(user.Id, "LoginRejectedInvalidRoleCount",
                user.Id.ToString(), null, new { roleCount = roles.Count }, cancellationToken);
            return GenericResult<LoginResponseDto>.Failure(
                "Account role configuration is invalid. Contact an administrator.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var permissions = await _permissionChecker.GetUserPermissionsAsync(user.Id, cancellationToken);

        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id, user.Email!, user.EmployeeId, roles, permissions, user.MustChangePassword);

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
        {
            return GenericResult<LoginResponseDto>.Failure(
                string.Join(", ", updateResult.Errors.Select(e => e.Description)));
        }

        await TryWriteAuditAsync(user.Id, "LoginSucceeded", user.Id.ToString(),
            null, new { mustChangePassword = user.MustChangePassword }, cancellationToken);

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

        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return GenericResult<LoginResponseDto>.Failure("Invalid access token");

        var tokenHash = _jwtTokenService.HashToken(request.RefreshToken);
        var stored = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);

        if (stored is null || stored.Value.UserId != userId)
            return GenericResult<LoginResponseDto>.Failure(InvalidRefreshMessage);

        // Reuse of a revoked refresh token revokes the entire active token family/sessions for that user.
        if (stored.Value.RevokedAt != null)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(userId, cancellationToken);
            await TryWriteAuditAsync(userId, "RefreshTokenReuseDetected", userId.ToString(),
                null, new { reusedTokenId = stored.Value.Id }, cancellationToken);
            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
            _securityCache?.InvalidateUser(userId);
            return GenericResult<LoginResponseDto>.Failure(InvalidRefreshMessage);
        }

        if (stored.Value.ExpiresAt <= DateTime.UtcNow)
            return GenericResult<LoginResponseDto>.Failure(InvalidRefreshMessage);

        var user = await _userManager.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);

        if (user is null)
            return GenericResult<LoginResponseDto>.Failure("User not found");

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            || await _userManager.IsLockedOutAsync(user))
        {
            return GenericResult<LoginResponseDto>.Failure("Account is not active");
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count != 1)
            return GenericResult<LoginResponseDto>.Failure("Account role configuration is invalid");

        var newTokenId = Guid.NewGuid();
        var rotated = await _refreshTokenRepository.TryRevokeForRotationAsync(
            stored.Value.Id,
            newTokenId,
            cancellationToken);

        if (!rotated)
        {
            await _refreshTokenRepository.RevokeAllForUserAsync(userId, cancellationToken);
            await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
            return GenericResult<LoginResponseDto>.Failure(InvalidRefreshMessage);
        }

        var permissions = await _permissionChecker.GetUserPermissionsAsync(user.Id, cancellationToken);

        var newAccessToken = _jwtTokenService.GenerateAccessToken(
            user.Id, user.Email!, user.EmployeeId, roles, permissions, user.MustChangePassword);

        var (newRefreshTokenValue, newTokenHash, newRefreshExpiresAt) =
            _jwtTokenService.GenerateRefreshToken();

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

        if (stored is null || stored.Value.UserId != _currentUser.UserId.Value)
            return Result.Failure("Invalid refresh token");

        if (stored.Value.RevokedAt is not null)
            return Result.Success;

        await _refreshTokenRepository.RevokeAsync(
            stored.Value.Id,
            null,
            cancellationToken);

        await TryWriteAuditAsync(_currentUser.UserId.Value, "Logout",
            _currentUser.UserId.Value.ToString(), null, null, cancellationToken);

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

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            || await _userManager.IsLockedOutAsync(user))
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

        if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            || await _userManager.IsLockedOutAsync(user))
            return Result.Failure("Account is not active");

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
            return Result.Failure("New password must be different from the current password");

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
            return Result.Failure(string.Join(", ", result.Errors.Select(e => e.Description)));

        var wasFirstLogin = user.MustChangePassword;
        if (user.MustChangePassword)
        {
            user.MustChangePassword = false;
            user.ModifiedAt = DateTime.UtcNow;
            var flagResult = await _userManager.UpdateAsync(user);
            if (!flagResult.Succeeded)
                return Result.Failure(string.Join(", ", flagResult.Errors.Select(e => e.Description)));
        }

        await _refreshTokenRepository.RevokeAllForUserAsync(user.Id, cancellationToken);
        await TryWriteAuditAsync(user.Id, "ChangePassword", user.Id.ToString(),
            new { mustChangePassword = wasFirstLogin },
            new { mustChangePassword = user.MustChangePassword },
            cancellationToken);

        await _refreshTokenRepository.SaveChangesAsync(cancellationToken);
        _securityCache?.InvalidateUser(user.Id);

        return Result.Success;
    }

    private async Task TryWriteAuditAsync(
        Guid? actorId,
        string action,
        string entityId,
        object? oldValues,
        object? newValues,
        CancellationToken cancellationToken)
    {
        if (_auditLogRepository is null)
            return;

        await _auditLogRepository.AddAsync(new AuditLog
        {
            ActorId = actorId,
            Action = action,
            EntityType = nameof(ApplicationUser),
            EntityId = entityId,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues),
            OccurredAt = DateTime.UtcNow
        }, cancellationToken);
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
            permissions,
            user.MustChangePassword);
    }
}
