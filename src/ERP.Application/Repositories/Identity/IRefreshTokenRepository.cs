namespace ERP.Application.Repositories.Identity;

public interface IRefreshTokenRepository
{
    Task AddAsync(
        Guid id,
        Guid userId,
        string tokenHash,
        DateTime expiresAt,
        string? createdByIp,
        CancellationToken cancellationToken = default);

    Task<(Guid Id, Guid UserId, DateTime ExpiresAt, DateTime? RevokedAt)?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    Task<bool> TryRevokeForRotationAsync(
        Guid id,
        Guid replacedByTokenId,
        CancellationToken cancellationToken = default);

    Task RevokeAsync(
        Guid id,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task RevokeAllForRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}