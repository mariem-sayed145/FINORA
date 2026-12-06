using System.Reflection;
using ERP.API.Controllers;
using ERP.Application.Common.Security;
using ERP.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace ERP.IntegrationTests;

/// <summary>
/// Guards the authorization model: no endpoint can be added without protection, and every policy,
/// permission and role grant refers to a permission that really exists in the catalog.
/// </summary>
public class AuthorizationCoverageTests
{
    private static IEnumerable<MethodInfo> Actions() =>
        typeof(AuthController).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any());

    private static IEnumerable<AuthorizeAttribute> AuthorizeAttributes(MethodInfo action) =>
        action.GetCustomAttributes<AuthorizeAttribute>(true)
            .Concat(action.DeclaringType!.GetCustomAttributes<AuthorizeAttribute>(true));

    [Fact]
    public void Every_action_requires_authentication_or_is_explicitly_anonymous()
    {
        var unprotected = Actions()
            .Where(a => !a.GetCustomAttributes<AllowAnonymousAttribute>(true).Any()
                        && !AuthorizeAttributes(a).Any())
            .Select(a => $"{a.DeclaringType!.Name}.{a.Name}")
            .ToList();

        Assert.True(unprotected.Count == 0, "Unprotected actions: " + string.Join(", ", unprotected));
    }

    [Fact]
    public void Every_policy_used_by_a_controller_is_a_known_permission()
    {
        var unknown = Actions()
            .SelectMany(AuthorizeAttributes)
            .Select(a => a.Policy)
            .Where(p => !string.IsNullOrWhiteSpace(p) && !Permissions.All.Contains(p!))
            .Distinct()
            .ToList();

        Assert.True(unknown.Count == 0, "Unknown policies: " + string.Join(", ", unknown));
    }

    [Fact]
    public void Permission_catalog_has_unique_ids_and_well_formed_codes()
    {
        var defs = Permissions.Definitions;

        Assert.Equal(defs.Count, defs.Select(d => d.Code).Distinct().Count());
        Assert.Equal(defs.Count, defs.Select(d => d.Id).Distinct().Count());
        Assert.All(defs, d =>
        {
            var parts = d.Code.Split('.');
            Assert.Equal(3, parts.Length);
            Assert.Equal(d.Module, parts[0]);
        });
    }

    [Fact]
    public void Role_matrix_only_grants_permissions_that_exist()
    {
        var unknown = RolePermissionMatrix.Defaults
            .SelectMany(r => r.Value.Select(code => (Role: r.Key, Code: code)))
            .Where(x => !Permissions.All.Contains(x.Code))
            .Select(x => $"{x.Role}:{x.Code}")
            .ToList();

        Assert.True(unknown.Count == 0, "Unknown grants: " + string.Join(", ", unknown));
    }
}
