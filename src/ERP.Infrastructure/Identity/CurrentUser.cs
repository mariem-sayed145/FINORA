using System.Security.Claims;
using ERP.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Http;

namespace ERP.Infrastructure.Identity;

/// <summary>
/// Resolves caller identity from the authenticated JWT principal, while reading
/// authorization-sensitive attributes (Role, EmployeeId, Permissions, MustChangePassword)
/// strictly from the per-request authoritative server-side security state so stale
/// JWT claims cannot influence authorization or F-003 data-scope decisions.
/// </summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IUserSecurityCache? _securityCache;

    public CurrentUser(
        IHttpContextAccessor httpContextAccessor,
        IUserSecurityCache? securityCache = null)
    {
        _httpContextAccessor = httpContextAccessor;
        _securityCache = securityCache;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var value = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public string? Email => User?.FindFirstValue(ClaimTypes.Email);

    public Guid? EmployeeId => ResolveValidState()?.EmployeeId;

    public IReadOnlyList<string> Roles =>
        ResolveValidState()?.Roles ?? Array.Empty<string>();

    public IReadOnlyList<string> Permissions =>
        ResolveValidState()?.Permissions.ToList().AsReadOnly()
        ?? (IReadOnlyList<string>)Array.Empty<string>();

    public bool MustChangePassword =>
        ResolveRawState()?.MustChangePassword ?? false;

    public bool HasPermission(string permission) =>
        ResolveValidState()?.HasPermission(permission) ?? false;

    public bool IsInRole(string role) =>
        ResolveValidState()?.IsInRole(role) ?? false;

    private UserSecurityState? ResolveValidState()
    {
        var state = ResolveRawState();
        if (state is null || !state.IsActive || !state.HasSingleRole)
            return null;

        return state;
    }

    private UserSecurityState? ResolveRawState()
    {
        if (!IsAuthenticated || !UserId.HasValue)
            return null;

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is not null &&
            httpContext.Items.TryGetValue(UserSecurityCache.HttpContextSecurityStateKey, out var itemObj) &&
            itemObj is UserSecurityState cachedState &&
            cachedState.UserId == UserId.Value)
        {
            return cachedState;
        }

        if (_securityCache is null)
            return null;

        var resolved = _securityCache.GetAsync(UserId.Value).GetAwaiter().GetResult();
        if (resolved is not null && httpContext is not null)
            httpContext.Items[UserSecurityCache.HttpContextSecurityStateKey] = resolved;

        return resolved;
    }
}