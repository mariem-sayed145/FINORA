using System.Security.Claims;
using ERP.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Authorization;

namespace ERP.API.Authorization;


public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IUserSecurityCache _securityCache;

    public PermissionAuthorizationHandler(IUserSecurityCache securityCache)
    {
        _securityCache = securityCache;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var idClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idClaim, out var userId))
            return;

        var state = await _securityCache.GetAsync(userId);
        if (state is null || !state.IsActive || !state.HasSingleRole)
            return;

        if (state.HasPermission(requirement.Permission))
            context.Succeed(requirement);
    }
}
