using System.Security.Claims;
using ERP.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Authorization;

namespace ERP.API.Authorization;



public sealed class AccountEnforcementMiddleware
{
    private static readonly string[] PasswordChangeAllowedRoutes =
    [
        "/api/v1/auth/change-password",
        "/api/v1/auth/logout",
        "/api/v1/auth/me"
    ];

    private readonly RequestDelegate _next;

    public AccountEnforcementMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUserSecurityCache securityCache)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var idClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idClaim, out var userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var state = await securityCache.GetAsync(userId, context.RequestAborted);
        if (state is null || !state.IsActive || !state.HasSingleRole)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        if (state.MustChangePassword)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var allowed = PasswordChangeAllowedRoutes.Any(route =>
                path.Equals(route, StringComparison.OrdinalIgnoreCase));

            if (!allowed)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "PASSWORD_CHANGE_REQUIRED",
                    message = "Temporary password must be changed on first login before accessing other resources."
                }, context.RequestAborted);
                return;
            }
        }

        await _next(context);
    }
}
