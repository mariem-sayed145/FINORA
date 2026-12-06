using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ERP.API.Swagger;

/// <summary>
/// Documents authorization in the OpenAPI output: marks protected operations with the bearer scheme, adds the
/// 401/403 responses and lists the permission (policy) each operation requires.
/// </summary>
public sealed class PermissionOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var attributes = context.MethodInfo.GetCustomAttributes(true)
            .Concat(context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? Array.Empty<object>())
            .ToList();

        if (attributes.OfType<AllowAnonymousAttribute>().Any())
            return;

        var authorize = attributes.OfType<AuthorizeAttribute>().ToList();
        if (authorize.Count == 0)
            return;

        operation.Responses.TryAdd("401", new OpenApiResponse
        {
            Description = "Unauthorized: the access token is missing, invalid or expired."
        });
        operation.Responses.TryAdd("403", new OpenApiResponse
        {
            Description = "Forbidden: the signed-in user does not have the required permission."
        });

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            }] = Array.Empty<string>()
        });

        var policies = authorize
            .Select(a => a.Policy)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct()
            .ToList();

        if (policies.Count > 0)
        {
            var note = $"**Required permission:** `{string.Join("`, `", policies)}`";
            operation.Description = string.IsNullOrWhiteSpace(operation.Description)
                ? note
                : $"{operation.Description}\n\n{note}";
        }
    }
}
