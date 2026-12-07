using ERP.Application.Abstractions.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ERP.Infrastructure.Identity;

/// <summary>
/// Server-side cached lookup of user active status, single-role invariant,
/// first-login password state, and live role permissions, using an epoch counter
/// and per-user keys for immediate O(1) invalidation on role/permission changes.
/// </summary>
public sealed class UserSecurityCache : IUserSecurityCache
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);

    private readonly IMemoryCache _cache;
    private readonly FinoraDbContext _context;
    private long _globalEpoch;

    public UserSecurityCache(IMemoryCache cache, FinoraDbContext context)
    {
        _cache = cache;
        _context = context;
    }

    public async Task<UserSecurityState?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var epoch = Volatile.Read(ref _globalEpoch);
        var key = BuildKey(userId, epoch);

        if (_cache.TryGetValue(key, out UserSecurityState? cached) && cached is not null)
            return cached;

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
            return null;

        var roles = await (
            from ur in _context.Set<IdentityUserRole<Guid>>().AsNoTracking()
            join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.UserId == userId && r.Name != null
            select new { r.Id, Name = r.Name! }
        ).ToListAsync(cancellationToken);

        var roleNames = roles.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var roleIds = roles.Select(r => r.Id).Distinct().ToList();

        var permissions = roleIds.Count == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await _context.RolePermissions
                .AsNoTracking()
                .Where(rp => roleIds.Contains(rp.RoleId))
                .Select(rp => rp.Permission.Code)
                .Distinct()
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var isLockedOut = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;
        var isActive = !user.IsDeleted
            && string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase)
            && !isLockedOut;

        var state = new UserSecurityState(
            user.Id,
            isActive,
            isLockedOut,
            user.MustChangePassword,
            user.EmployeeId,
            roleNames.AsReadOnly(),
            permissions);

        _cache.Set(key, state, CacheTtl);
        return state;
    }

    public void InvalidateUser(Guid userId)
    {
        var epoch = Volatile.Read(ref _globalEpoch);
        _cache.Remove(BuildKey(userId, epoch));
    }

    public void InvalidateAll()
    {
        Interlocked.Increment(ref _globalEpoch);
    }

    private static string BuildKey(Guid userId, long epoch) => $"auth_sec:{epoch}:{userId:N}";
}
