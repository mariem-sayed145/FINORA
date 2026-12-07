using ERP.Application.Repositories.Identity;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Identity;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly FinoraDbContext _context;

    public RefreshTokenRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(
        Guid id,
        Guid userId,
        string tokenHash,
        DateTime expiresAt,
        string? createdByIp,
        CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens.AddAsync(new RefreshToken
        {
            Id = id,
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = createdByIp
        }, cancellationToken);
    }

    public async Task<(Guid Id, Guid UserId, DateTime ExpiresAt, DateTime? RevokedAt)?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        var token = await _context.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        if (token is null)
            return null;

        return (token.Id, token.UserId, token.ExpiresAt, token.RevokedAt);
    }

    public async Task<bool> TryRevokeForRotationAsync(
        Guid id,
        Guid replacedByTokenId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (!_context.Database.IsRelational())
        {
            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(x => x.Id == id && x.RevokedAt == null && x.ExpiresAt > now, cancellationToken);
            if (token is null)
                return false;

            token.RevokedAt = now;
            token.ReplacedByTokenId = replacedByTokenId;
            return true;
        }

        // Atomic single-use rotation on SQL Server to prevent concurrent replay races.
        var affected = await _context.RefreshTokens
            .Where(x => x.Id == id && x.RevokedAt == null && x.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.ReplacedByTokenId, replacedByTokenId),
                cancellationToken);

        return affected == 1;
    }

    public async Task RevokeAsync(
        Guid id,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken = default)
    {
        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (token is null)
            return;

        token.RevokedAt = DateTime.UtcNow;
        token.ReplacedByTokenId = replacedByTokenId;
    }

    public async Task RevokeAllForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tokens = await _context.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
            token.RevokedAt = DateTime.UtcNow;
    }

    public async Task RevokeAllForRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var userIds = await _context.Set<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>>()
            .Where(ur => ur.RoleId == roleId)
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (userIds.Count == 0)
            return;

        var tokens = await _context.RefreshTokens
            .Where(x => userIds.Contains(x.UserId) && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
            token.RevokedAt = DateTime.UtcNow;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}