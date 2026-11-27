using ERP.Application.Common.Results;
using ERP.Application.DTOs.Authentication;

namespace ERP.Application.Services.Interfaces.Identity;

public interface IAuthService
{
    Task<GenericResult<LoginResponseDto>> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<GenericResult<LoginResponseDto>> RefreshTokenAsync(
        RefreshTokenRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<Result> LogoutAsync(
        LogoutRequestDto request,
        CancellationToken cancellationToken = default);

    Task<GenericResult<CurrentUserDto>> GetCurrentUserAsync(
        CancellationToken cancellationToken = default);

    Task<Result> ChangePasswordAsync(
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default);
}