using ERP.Application.Abstractions.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Identity;

/// <summary>
/// Authoritative per-request server-side resolver for user active status, lockout,
/// single-role invariant, first-login password state, EmployeeId, and live permissions.
/// Resolved at most once per HTTP request (cached within the current request scope)
/// so permission, role, status, and EmployeeId updates take effect immediately on
/// the very next request across all API instances without cross-request staleness.
/// </summary>
public sealed class UserSecurityCache : IUserSecurityCache
{
    internal const string HttpContextSecurityStateKey = "__FINORA_USER_SECURITY_STATE";

    private readonly FinoraDbContext _context;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly Dictionary<Guid, UserSecurityState?> _scopedCache = [];

    public UserSecurityCache(
        FinoraDbContext context,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<UserSecurityState?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (_scopedCache.TryGetValue(userId, out var scopedState))
            return scopedState;

        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext is not null &&
            httpContext.Items.TryGetValue(HttpContextSecurityStateKey, out var itemObj) &&
            itemObj is UserSecurityState itemState &&
            itemState.UserId == userId)
        {
            _scopedCache[userId] = itemState;
            return itemState;
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            _scopedCache[userId] = null;
            return null;
        }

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

        _scopedCache[userId] = state;
        if (httpContext is not null)
            httpContext.Items[HttpContextSecurityStateKey] = state;

        return state;
    }

    public void InvalidateUser(Guid userId)
    {
        _scopedCache.Remove(userId);
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext is not null &&
            httpContext.Items.TryGetValue(HttpContextSecurityStateKey, out var itemObj) &&
            itemObj is UserSecurityState itemState &&
            itemState.UserId == userId)
        {
            httpContext.Items.Remove(HttpContextSecurityStateKey);
        }
    }

    public void InvalidateAll()
    {
        _scopedCache.Clear();
        _httpContextAccessor?.HttpContext?.Items.Remove(HttpContextSecurityStateKey);
    }
}
