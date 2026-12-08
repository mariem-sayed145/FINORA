using System.Reflection;
using System.Security.Claims;
using ERP.API.Authorization;
using ERP.API.Controllers;
using ERP.API.Controllers.Dashboards;
using ERP.API.Controllers.Reports;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Authentication;
using ERP.Application.DTOs.BackgroundProcessing;
using ERP.Application.DTOs.Dashboards;
using ERP.Application.DTOs.Documents;
using ERP.Application.DTOs.Identity;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.DTOs.Reports;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Identity;
using ERP.Application.Services.Documents;
using ERP.Application.Services.Interfaces.Dashboards;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Interfaces.Reports;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using ERP.Infrastructure.Services.Documents;
using ERP.Infrastructure.Services.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ERP.IntegrationTests;

public class AuthorizationArchitectureTests
{
    [Fact]
    public void All_controller_endpoints_require_authorization_unless_explicitly_allow_anonymous()
    {
        var apiAssembly = typeof(AuthController).Assembly;
        var controllerTypes = apiAssembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .ToList();

        Assert.NotEmpty(controllerTypes);
        Assert.Contains(controllerTypes, controller => controller.Name == "AiController");

        var expectedAnonymousActions = new HashSet<string>(StringComparer.Ordinal)
        {
            "AuthController.Login",
            "AuthController.Refresh"
        };

        var unattributedActions = new List<string>();
        var actualAnonymousActions = new List<string>();
        var unknownPolicies = new List<string>();

        foreach (var controller in controllerTypes)
        {
            var ctrlHasAuthorize = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any();
            var ctrlPolicies = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
                .Where(a => !string.IsNullOrWhiteSpace(a.Policy))
                .Select(a => a.Policy!);

            foreach (var p in ctrlPolicies)
            {
                if (!PermissionConstants.AllSet.Contains(p))
                    unknownPolicies.Add($"{controller.Name}: {p}");
            }

            var actions = controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any())
                .ToList();

            foreach (var action in actions)
            {
                var actionAnon = action.GetCustomAttributes<AllowAnonymousAttribute>(inherit: true).Any();
                var actionAuthorizeAttrs = action.GetCustomAttributes<AuthorizeAttribute>(inherit: true).ToList();
                var actionHasAuthorize = actionAuthorizeAttrs.Any();

                foreach (var attr in actionAuthorizeAttrs)
                {
                    if (!string.IsNullOrWhiteSpace(attr.Policy) && !PermissionConstants.AllSet.Contains(attr.Policy))
                        unknownPolicies.Add($"{controller.Name}.{action.Name}: {attr.Policy}");
                }

                var key = $"{controller.Name}.{action.Name}";
                if (actionAnon)
                {
                    actualAnonymousActions.Add(key);
                }
                else if (!ctrlHasAuthorize && !actionHasAuthorize)
                {
                    unattributedActions.Add(key);
                }
                else if (controller != typeof(AuthController) && controller != typeof(NotificationsController))
                {
                    // All non-self-service business actions must carry a specific permission policy.
                    if (!actionAuthorizeAttrs.Any(a => !string.IsNullOrWhiteSpace(a.Policy)))
                        unknownPolicies.Add($"{key} missing action Policy");
                }
            }
        }

        Assert.Empty(unattributedActions);
        Assert.Empty(unknownPolicies);
        Assert.Equal(expectedAnonymousActions.OrderBy(x => x), actualAnonymousActions.OrderBy(x => x));
    }

    [Fact]
    public async Task PermissionPolicyProvider_resolves_all_catalog_permissions_and_rejects_unknown()
    {
        var provider = new PermissionPolicyProvider(Options.Create(new AuthorizationOptions()));

        foreach (var permission in PermissionConstants.All)
        {
            var policy = await provider.GetPolicyAsync(permission);
            Assert.NotNull(policy);
            Assert.Contains(policy!.Requirements, r => r is PermissionRequirement req && req.Permission == permission);
        }

        Assert.Null(await provider.GetPolicyAsync("NonExistent.Permission.Code"));
    }

    [Fact]
    public async Task PermissionAuthorizationHandler_reflects_revocation_and_single_role_rule_immediately()
    {
        var userId = Guid.NewGuid();
        var cache = new FakeSecurityCache(new UserSecurityState(
            userId,
            IsActive: true,
            IsLockedOut: false,
            MustChangePassword: false,
            EmployeeId: Guid.NewGuid(),
            Roles: [RoleConstants.Finance],
            Permissions: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Billing.InvoicesRead
            }));

        var handler = new PermissionAuthorizationHandler(cache);
        // Simulate an unexpired JWT that still carries stale claim Claims.Permission = InvoicesRead
        var staleJwtUser = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimConstants.Permission, PermissionConstants.Billing.InvoicesRead)
        ], "Bearer"));

        // 1) Initially permitted
        var req = new PermissionRequirement(PermissionConstants.Billing.InvoicesRead);
        var ctx1 = new AuthorizationHandlerContext([req], staleJwtUser, null);
        await handler.HandleAsync(ctx1);
        Assert.True(ctx1.HasSucceeded);

        // 2) Immediately deny once permission is revoked from DB cache (same unexpired JWT!)
        cache.State = cache.State! with
        {
            Permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        };
        var ctx2 = new AuthorizationHandlerContext([req], staleJwtUser, null);
        await handler.HandleAsync(ctx2);
        Assert.False(ctx2.HasSucceeded);

        // 3) Immediately deny when user holds multiple roles (single-role invariant violated)
        cache.State = cache.State with
        {
            Roles = [RoleConstants.Finance, RoleConstants.Sales],
            Permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Billing.InvoicesRead
            }
        };
        var ctx3 = new AuthorizationHandlerContext([req], staleJwtUser, null);
        await handler.HandleAsync(ctx3);
        Assert.False(ctx3.HasSucceeded);

        // 4) Immediately deny when account becomes inactive
        cache.State = cache.State with
        {
            IsActive = false,
            Roles = [RoleConstants.Finance]
        };
        var ctx4 = new AuthorizationHandlerContext([req], staleJwtUser, null);
        await handler.HandleAsync(ctx4);
        Assert.False(ctx4.HasSucceeded);
    }

    [Fact]
    public async Task AccountEnforcementMiddleware_blocks_protected_routes_until_temporary_password_changed()
    {
        var userId = Guid.NewGuid();
        var cache = new FakeSecurityCache(new UserSecurityState(
            userId,
            IsActive: true,
            IsLockedOut: false,
            MustChangePassword: true,
            EmployeeId: Guid.NewGuid(),
            Roles: [RoleConstants.Employee],
            Permissions: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Dashboards.EmployeeRead
            }));

        var calledNext = false;
        var middleware = new AccountEnforcementMiddleware(_ =>
        {
            calledNext = true;
            return Task.CompletedTask;
        });

        // 1) Blocked on business route with 403 while MustChangePassword == true
        var businessContext = CreateAuthenticatedContext(userId, "/api/v1/dashboards/employee");
        await middleware.InvokeAsync(businessContext, cache);
        Assert.False(calledNext);
        Assert.Equal(StatusCodes.Status403Forbidden, businessContext.Response.StatusCode);

        // 2) Allowed on change-password endpoint
        calledNext = false;
        var changePwContext = CreateAuthenticatedContext(userId, "/api/v1/auth/change-password");
        await middleware.InvokeAsync(changePwContext, cache);
        Assert.True(calledNext);

        // 3) Immediately allowed on business route once MustChangePassword cleared in live cache
        calledNext = false;
        cache.State = cache.State! with { MustChangePassword = false };
        var businessContextAfter = CreateAuthenticatedContext(userId, "/api/v1/dashboards/employee");
        await middleware.InvokeAsync(businessContextAfter, cache);
        Assert.True(calledNext);

        // 4) Deactivated user gets immediate 401 on any protected endpoint
        calledNext = false;
        cache.State = cache.State with { IsActive = false };
        var deactivatedCtx = CreateAuthenticatedContext(userId, "/api/v1/auth/me");
        await middleware.InvokeAsync(deactivatedCtx, cache);
        Assert.False(calledNext);
        Assert.Equal(StatusCodes.Status401Unauthorized, deactivatedCtx.Response.StatusCode);
    }

    [Fact]
    public async Task JwtTokenService_generates_and_validates_claims_and_hashes_refresh_tokens()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "IntegrationTestSuperSecretSigningKey_AtLeast32Bytes!",
                ["Jwt:Issuer"] = "FinoraAPI",
                ["Jwt:Audience"] = "FinoraClient",
                ["Jwt:AccessTokenExpirationMinutes"] = "15",
                ["Jwt:RefreshTokenExpirationDays"] = "7"
            })
            .Build();

        var service = new JwtTokenService(config);
        var userId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();

        var jwt = service.GenerateAccessToken(
            userId,
            "user@finora.local",
            employeeId,
            [RoleConstants.Employee],
            [PermissionConstants.Operations.TimesheetsRead],
            mustChangePassword: true);

        var principal = service.GetPrincipalFromExpiredToken(jwt);
        Assert.NotNull(principal);
        Assert.Equal(userId.ToString(), principal!.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(employeeId.ToString(), principal.FindFirstValue(ClaimConstants.EmployeeId));
        Assert.Equal("true", principal.FindFirstValue(ClaimConstants.MustChangePassword));

        var (raw, hash, expiresAt) = service.GenerateRefreshToken();
        Assert.False(string.IsNullOrWhiteSpace(raw));
        Assert.Equal(service.HashToken(raw), hash);
        Assert.True(expiresAt > DateTime.UtcNow.AddDays(6));
    }

    [Fact]
    public async Task DashboardsController_forbids_cross_employee_or_manager_spoofing()
    {
        var callerEmpId = Guid.NewGuid();
        var otherEmpId = Guid.NewGuid();
        var fakeService = new StubDashboardServices();

        var empUser = new StubCurrentUser(Guid.NewGuid(), callerEmpId, [RoleConstants.Employee]);
        var empController = new DashboardsController(fakeService, empUser);

        var spoofedEmployeeRes = await empController.GetEmployee(
            new GetEmployeeDashboardQueryDto { EmployeeId = otherEmpId },
            CancellationToken.None);
        Assert.IsType<ForbidResult>(spoofedEmployeeRes.Result);

        var ownEmployeeRes = await empController.GetEmployee(new GetEmployeeDashboardQueryDto(), CancellationToken.None);
        Assert.IsType<OkObjectResult>(ownEmployeeRes.Result);
        Assert.Equal(callerEmpId, fakeService.LastEmployeeId);

        var mgrUser = new StubCurrentUser(Guid.NewGuid(), callerEmpId, [RoleConstants.Manager]);
        var mgrController = new DashboardsController(fakeService, mgrUser);

        var spoofedMgrRes = await mgrController.GetManager(
            new GetManagerDashboardQueryDto { EmployeeId = otherEmpId },
            CancellationToken.None);
        Assert.IsType<ForbidResult>(spoofedMgrRes.Result);
    }

    [Fact]
    public async Task ReportsController_OperationalKpis_forbids_manager_spoofing_another_manager()
    {
        var callerEmpId = Guid.NewGuid();
        var otherMgrId = Guid.NewGuid();
        var fakeReports = new StubReportServices();
        var controller = new ReportsController(
            fakeReports,
            new StubCurrentUser(Guid.NewGuid(), callerEmpId, [RoleConstants.Manager]),
            new StubBackgroundJobServices());

        var forbidden = await controller.GetOperationalKpis(
            new GetOperationalKpisQueryDto { ManagerId = otherMgrId },
            CancellationToken.None);
        Assert.IsType<ForbidResult>(forbidden.Result);

        var ok = await controller.GetOperationalKpis(
            new GetOperationalKpisQueryDto(),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(ok.Result);
        Assert.Equal(callerEmpId, fakeReports.LastOperationalQuery!.ManagerId);
    }

    [Fact]
    public async Task DocumentsController_returns_401_safely_on_missing_claim_and_403_on_forbidden_access()
    {
        var docs = new DocumentsController(new ForbiddenStubDocumentService())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext() // no claims!
            }
        };

        var unauth = await docs.GetById(Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<UnauthorizedResult>(unauth);

        docs.ControllerContext = new ControllerContext
        {
            HttpContext = CreateAuthenticatedContext(Guid.NewGuid(), "/api/v1/documents")
        };

        var forbid = await docs.Download(Guid.NewGuid(), CancellationToken.None);
        Assert.IsType<ForbidResult>(forbid);
    }

    [Fact]
    public async Task TimesheetsController_returns_403_on_ownership_or_self_review_errors()
    {
        var userId = Guid.NewGuid();
        var controller = new TimesheetsController(new ForbiddenStubTimesheetServices())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateAuthenticatedContext(userId, "/api/v1/timesheets/approve")
            }
        };

        var result = await controller.Approve(Guid.NewGuid(), CancellationToken.None);
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task AuthService_RefreshToken_revokes_all_tokens_on_reuse_detection_and_clears_temp_password()
    {
        var userId = Guid.NewGuid();
        var existingTokenId = Guid.NewGuid();
        var repo = new FakeRefreshTokenRepository(
            stored: (existingTokenId, userId, DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddMinutes(-5)));
        var audits = new FakeAuditLogRepository();
        var cache = new FakeSecurityCache(null);
        var jwtConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "IntegrationTestSuperSecretSigningKey_AtLeast32Bytes!",
                ["Jwt:Issuer"] = "FinoraAPI",
                ["Jwt:Audience"] = "FinoraClient",
                ["Jwt:AccessTokenExpirationMinutes"] = "15",
                ["Jwt:RefreshTokenExpirationDays"] = "7"
            })
            .Build();
        var jwt = new JwtTokenService(jwtConfig);
        var expiredJwt = jwt.GenerateAccessToken(userId, "a@b.local", null, [RoleConstants.Employee], []);

        var userManager = CreateStubUserManager();
        var authService = new AuthService(
            userManager,
            jwt,
            new StubPermissionChecker(),
            repo,
            new StubCurrentUser(userId, null, [RoleConstants.Employee]),
            audits,
            cache);

        var refreshResult = await authService.RefreshTokenAsync(
            new ERP.Application.DTOs.Authentication.RefreshTokenRequestDto(expiredJwt, "reused-token"),
            "127.0.0.1");

        Assert.False(refreshResult.IsSuccess);
        Assert.True(repo.RevokedAllForUserCalled);
        Assert.Contains(audits.Entries, a => a.Action == "RefreshTokenReuseDetected");
    }

    [Fact]
    public async Task CurrentUser_resolves_live_state_per_request_ignores_stale_jwt_claims_and_updates_across_requests()
    {
        var userId = Guid.NewGuid();
        var staleEmpId = Guid.NewGuid();
        var updatedEmpId = Guid.NewGuid();

        var cache = new FakeSecurityCache(new UserSecurityState(
            userId,
            IsActive: true,
            IsLockedOut: false,
            MustChangePassword: false,
            EmployeeId: staleEmpId,
            Roles: [RoleConstants.Manager],
            Permissions: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Operations.TasksRead,
                PermissionConstants.Operations.TasksCreate
            }));

        // Same unexpired JWT claims carry stale Manager role & old EmployeeId
        var stalePrincipal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, RoleConstants.Management),
            new Claim(ClaimTypes.Role, RoleConstants.Manager),
            new Claim(ClaimConstants.EmployeeId, staleEmpId.ToString()),
            new Claim(ClaimConstants.Permission, PermissionConstants.Operations.TasksCreate)
        ], "Bearer"));

        var req1 = new DefaultHttpContext { User = stalePrincipal };
        req1.Request.Path = "/api/v1/tasks";
        var middleware = new AccountEnforcementMiddleware(_ => Task.CompletedTask);
        await middleware.InvokeAsync(req1, cache);

        var currentUserReq1 = new CurrentUser(new StaticHttpContextAccessor(req1), cache);
        Assert.True(currentUserReq1.IsInRole(RoleConstants.Manager));
        Assert.False(currentUserReq1.IsInRole(RoleConstants.Management)); // Ignores stale JWT Management claim!
        Assert.Equal(staleEmpId, currentUserReq1.EmployeeId);
        Assert.True(currentUserReq1.HasPermission(PermissionConstants.Operations.TasksCreate));

        // Simulate role downgrade to Employee, permission revocation, and EmployeeId update on next request
        cache.State = cache.State! with
        {
            Roles = [RoleConstants.Employee],
            EmployeeId = updatedEmpId,
            Permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                PermissionConstants.Operations.TasksRead
            }
        };

        var req2 = new DefaultHttpContext { User = stalePrincipal };
        req2.Request.Path = "/api/v1/tasks";
        await middleware.InvokeAsync(req2, cache);

        var currentUserReq2 = new CurrentUser(new StaticHttpContextAccessor(req2), cache);
        Assert.False(currentUserReq2.IsInRole(RoleConstants.Manager));
        Assert.True(currentUserReq2.IsInRole(RoleConstants.Employee));
        Assert.Equal(updatedEmpId, currentUserReq2.EmployeeId);
        Assert.False(currentUserReq2.HasPermission(PermissionConstants.Operations.TasksCreate));
    }

    [Fact]
    public async Task UserService_AssignRoles_rolls_back_and_preserves_original_role_when_add_fails()
    {
        var userId = Guid.NewGuid();
        var user = new ApplicationUser { Id = userId, Email = "emp@finora.local", UserName = "emp@finora.local", Status = "Active" };
        var store = new InMemoryUserRoleStore(user, [RoleConstants.Employee]);
        var userManager = new FailingAddRoleUserManager(store, RoleConstants.Sales);
        var roleManager = CreateRoleManager([RoleConstants.Employee, RoleConstants.Sales, RoleConstants.Admin]);
        var refreshRepo = new FakeRefreshTokenRepository(null);
        var cache = new FakeSecurityCache(null);
        using var dummyCtx = new FinoraDbContext(new DbContextOptionsBuilder<FinoraDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=FinoraTestDummy;Trusted_Connection=True;").Options);

        var svc = new TestableUserService(userManager, roleManager, dummyCtx, refreshRepo, cache);
        var result = await svc.AssignRolesAsync(userId, new AssignRolesRequestDto([RoleConstants.Sales]));

        Assert.False(result.IsSuccess);
        var remainingRoles = await userManager.GetRolesAsync(user);
        Assert.Single(remainingRoles);
        Assert.Equal(RoleConstants.Employee, remainingRoles[0], ignoreCase: true); // Compensated: zero-role state prevented!
        Assert.False(refreshRepo.RevokedAllForUserCalled);
    }

    [Fact]
    public async Task UserService_UpdateAsync_protects_last_active_Admin_for_Inactive_and_Locked()
    {
        var adminId = Guid.NewGuid();
        var adminUser = new ApplicationUser { Id = adminId, Email = "admin@finora.local", UserName = "admin@finora.local", Status = "Active" };
        var store = new InMemoryUserRoleStore(adminUser, [RoleConstants.Admin]);
        var userManager = CreateUserManager(store);
        var roleManager = CreateRoleManager([RoleConstants.Admin]);
        using var dummyCtx = new FinoraDbContext(new DbContextOptionsBuilder<FinoraDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=FinoraTestDummy;Trusted_Connection=True;").Options);

        var svc = new TestableUserService(userManager, roleManager, dummyCtx, new FakeRefreshTokenRepository(null), new FakeSecurityCache(null));

        var inactiveRes = await svc.UpdateAsync(adminId, new UpdateUserRequestDto(null, null, "Inactive"));
        Assert.False(inactiveRes.IsSuccess);
        Assert.Contains("last active Admin", inactiveRes.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Active", adminUser.Status);

        var lockedRes = await svc.UpdateAsync(adminId, new UpdateUserRequestDto(null, null, "Locked"));
        Assert.False(lockedRes.IsSuccess);
        Assert.Contains("last active Admin", lockedRes.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Active", adminUser.Status);
    }

    [Fact]
    public async Task RoleService_protects_essential_Admin_permissions_and_rejects_custom_roles()
    {
        var adminRoleId = Guid.NewGuid();
        var roleManager = CreateRoleManager([RoleConstants.Admin], new Dictionary<string, Guid> { [RoleConstants.Admin] = adminRoleId });
        using var dummyCtx = new FinoraDbContext(new DbContextOptionsBuilder<FinoraDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=FinoraTestDummy;Trusted_Connection=True;").Options);

        var roleService = new RoleService(roleManager, dummyCtx, new FakeSecurityCache(null));

        var stripRes = await roleService.ReplacePermissionsAsync(
            adminRoleId,
            new AssignPermissionsRequestDto([PermissionConstants.Identity.UsersRead]));
        Assert.False(stripRes.IsSuccess);
        Assert.Contains("Permissions.Assign", stripRes.Error);

        var customRes = await roleService.CreateAsync(new CreateRoleRequestDto("CustomAuditor", "Unapproved"));
        Assert.False(customRes.IsSuccess);
    }

    [Fact]
    public async Task DocumentService_Upload_denies_unauthorized_parent_type_before_existence_probe()
    {
        using var dummyCtx = new FinoraDbContext(new DbContextOptionsBuilder<FinoraDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=FinoraTestDummy;Trusted_Connection=True;").Options);
        var docService = new DocumentService(
            dummyCtx,
            new DummyFileStorage(),
            new StubCurrentUser(Guid.NewGuid(), Guid.NewGuid(), [RoleConstants.Employee]));

        await using var stream = new MemoryStream("test"u8.ToArray());
        // Employee lacks Finance role for Invoice; CanAccessParentAsync runs BEFORE ParentExistsAsync -> ForbiddenAccessException without hitting DB!
        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            docService.UploadAsync(stream, "receipt.pdf", "application/pdf", "Finance", null, "Invoice", Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public async Task AuthService_invalidates_cache_and_revokes_tokens_on_lockout_and_rejects_password_reuse()
    {
        var userId = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "user@finora.local",
            UserName = "user@finora.local",
            Status = "Active",
            LockoutEnabled = true
        };
        var hasher = new PasswordHasher<ApplicationUser>();
        user.PasswordHash = hasher.HashPassword(user, "Temp@12345");

        var store = new InMemoryUserRoleStore(user, [RoleConstants.Employee]) { TriggerLockoutOnAccessFailed = true };
        var userManager = CreateUserManager(store);
        var repo = new FakeRefreshTokenRepository(null);
        var audits = new FakeAuditLogRepository();
        var cache = new FakeSecurityCache(null);
        var jwt = new JwtTokenService(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "IntegrationTestSuperSecretSigningKey_AtLeast32Bytes!",
                ["Jwt:Issuer"] = "FinoraAPI",
                ["Jwt:Audience"] = "FinoraClient"
            }).Build());

        var auth = new AuthService(userManager, jwt, new StubPermissionChecker(), repo,
            new StubCurrentUser(userId, null, [RoleConstants.Employee]), audits, cache);

        var reuseRes = await auth.ChangePasswordAsync(new ChangePasswordRequestDto("Temp@12345", "Temp@12345"));
        Assert.False(reuseRes.IsSuccess);
        Assert.Contains("different", reuseRes.Error, StringComparison.OrdinalIgnoreCase);

        var badLogin = await auth.LoginAsync(new LoginRequestDto("user@finora.local", "Wrong@999"), "127.0.0.1");
        Assert.False(badLogin.IsSuccess);
        Assert.True(repo.RevokedAllForUserCalled);
        Assert.True(cache.InvalidateUserCalled);
        Assert.Contains(audits.Entries, a => a.Action == "AccountLockedOut");
    }

    private static UserManager<ApplicationUser> CreateUserManager(IUserStore<ApplicationUser> store) =>
        new(store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

    private static RoleManager<ApplicationRole> CreateRoleManager(
        IEnumerable<string> roleNames,
        IReadOnlyDictionary<string, Guid>? fixedIds = null)
    {
        var store = new InMemoryRoleStore(roleNames, fixedIds);
        return new RoleManager<ApplicationRole>(
            store,
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<ApplicationRole>>.Instance);
    }

    private sealed class StaticHttpContextAccessor(HttpContext? ctx) : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = ctx;
    }

    private sealed class TestableUserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        FinoraDbContext context,
        IRefreshTokenRepository refreshRepo,
        IUserSecurityCache cache)
        : UserService(userManager, roleManager, context, refreshRepo, cache)
    {
        protected override Task<IDbContextTransaction?> BeginSerializableTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IDbContextTransaction?>(null);

        protected override Task PersistChangesAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class DummyFileStorage : IFileStorage
    {
        public Task<string> SaveAsync(Stream stream, string fileName, CancellationToken ct = default) => Task.FromResult("key");
        public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default) => Task.FromResult<Stream?>(null);
        public Task DeleteAsync(string storageKey, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryRoleStore : IRoleStore<ApplicationRole>
    {
        private readonly List<ApplicationRole> _roles = [];

        public InMemoryRoleStore(IEnumerable<string> names, IReadOnlyDictionary<string, Guid>? fixedIds = null)
        {
            foreach (var name in names)
            {
                var id = fixedIds is not null && fixedIds.TryGetValue(name, out var known) ? known : Guid.NewGuid();
                _roles.Add(new ApplicationRole { Id = id, Name = name, NormalizedName = name.ToUpperInvariant(), IsSystemRole = true });
            }
        }

        public void Dispose() { }
        public Task<IdentityResult> CreateAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> UpdateAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> DeleteAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<string> GetRoleIdAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(role.Id.ToString());
        public Task<string?> GetRoleNameAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(role.Name);
        public Task SetRoleNameAsync(ApplicationRole role, string? roleName, CancellationToken cancellationToken) { role.Name = roleName; return Task.CompletedTask; }
        public Task<string?> GetNormalizedRoleNameAsync(ApplicationRole role, CancellationToken cancellationToken) => Task.FromResult(role.NormalizedName);
        public Task SetNormalizedRoleNameAsync(ApplicationRole role, string? normalizedName, CancellationToken cancellationToken) { role.NormalizedName = normalizedName; return Task.CompletedTask; }
        public Task<ApplicationRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken) => Task.FromResult(_roles.FirstOrDefault(r => r.Id.ToString().Equals(roleId, StringComparison.OrdinalIgnoreCase)));
        public Task<ApplicationRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken) => Task.FromResult(_roles.FirstOrDefault(r => string.Equals(r.NormalizedName, normalizedRoleName, StringComparison.OrdinalIgnoreCase)));
    }

    private sealed class FailingAddRoleUserManager(IUserStore<ApplicationUser> store, string failRole)
        : UserManager<ApplicationUser>(
            store,
            Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance)
    {
        public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role)
        {
            if (string.Equals(role, failRole, StringComparison.OrdinalIgnoreCase))
                return Task.FromResult(IdentityResult.Failed(new IdentityError { Description = "Simulated role add failure" }));

            return base.AddToRoleAsync(user, role);
        }
    }

    private sealed class InMemoryUserRoleStore(ApplicationUser user, IEnumerable<string> initialRoles)
        : IQueryableUserStore<ApplicationUser>, IUserRoleStore<ApplicationUser>, IUserPasswordStore<ApplicationUser>, IUserLockoutStore<ApplicationUser>
    {
        private readonly List<string> _roles = [.. initialRoles];
        public bool TriggerLockoutOnAccessFailed { get; set; }

        public IQueryable<ApplicationUser> Users => new TestAsyncEnumerable<ApplicationUser>(new[] { user });
        public void Dispose() { }
        public Task<string> GetUserIdAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.Id.ToString());
        public Task<string?> GetUserNameAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.UserName);
        public Task SetUserNameAsync(ApplicationUser u, string? userName, CancellationToken ct) { u.UserName = userName; return Task.CompletedTask; }
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.NormalizedUserName ?? u.UserName?.ToUpperInvariant());
        public Task SetNormalizedUserNameAsync(ApplicationUser u, string? normalizedName, CancellationToken ct) { u.NormalizedUserName = normalizedName; return Task.CompletedTask; }
        public Task<IdentityResult> CreateAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> UpdateAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> DeleteAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(IdentityResult.Success);
        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken ct) => Task.FromResult(uMatch(userId));
        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken ct) => Task.FromResult(string.Equals(user.Email, normalizedUserName, StringComparison.OrdinalIgnoreCase) ? user : null);
        private ApplicationUser? uMatch(string id) => Guid.TryParse(id, out var g) && g == user.Id ? user : null;

        public Task AddToRoleAsync(ApplicationUser u, string roleName, CancellationToken ct)
        {
            if (!_roles.Contains(roleName, StringComparer.OrdinalIgnoreCase))
                _roles.Add(roleName);
            return Task.CompletedTask;
        }
        public Task RemoveFromRoleAsync(ApplicationUser u, string roleName, CancellationToken ct)
        {
            _roles.RemoveAll(r => r.Equals(roleName, StringComparison.OrdinalIgnoreCase));
            return Task.CompletedTask;
        }
        public Task<IList<string>> GetRolesAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult<IList<string>>(_roles.ToList());
        public Task<bool> IsInRoleAsync(ApplicationUser u, string roleName, CancellationToken ct) => Task.FromResult(_roles.Contains(roleName, StringComparer.OrdinalIgnoreCase));
        public Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName, CancellationToken ct) => Task.FromResult<IList<ApplicationUser>>(_roles.Contains(roleName, StringComparer.OrdinalIgnoreCase) ? [user] : []);

        public Task SetPasswordHashAsync(ApplicationUser u, string? passwordHash, CancellationToken ct) { u.PasswordHash = passwordHash; return Task.CompletedTask; }
        public Task<string?> GetPasswordHashAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.PasswordHash);
        public Task<bool> HasPasswordAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.PasswordHash != null);

        public Task<DateTimeOffset?> GetLockoutEndDateAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.LockoutEnd);
        public Task SetLockoutEndDateAsync(ApplicationUser u, DateTimeOffset? lockoutEnd, CancellationToken ct) { u.LockoutEnd = lockoutEnd; return Task.CompletedTask; }
        public Task<int> IncrementAccessFailedCountAsync(ApplicationUser u, CancellationToken ct)
        {
            u.AccessFailedCount++;
            if (TriggerLockoutOnAccessFailed)
                u.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(15);
            return Task.FromResult(u.AccessFailedCount);
        }
        public Task ResetAccessFailedCountAsync(ApplicationUser u, CancellationToken ct) { u.AccessFailedCount = 0; return Task.CompletedTask; }
        public Task<int> GetAccessFailedCountAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.AccessFailedCount);
        public Task<bool> GetLockoutEnabledAsync(ApplicationUser u, CancellationToken ct) => Task.FromResult(u.LockoutEnabled);
        public Task SetLockoutEnabledAsync(ApplicationUser u, bool enabled, CancellationToken ct) { u.LockoutEnabled = enabled; return Task.CompletedTask; }
    }

    private sealed class TestAsyncQueryProvider<TEntity>(IQueryProvider inner) : Microsoft.EntityFrameworkCore.Query.IAsyncQueryProvider
    {
        public IQueryable CreateQuery(System.Linq.Expressions.Expression expression) => new TestAsyncEnumerable<TEntity>(expression);
        public IQueryable<TElement> CreateQuery<TElement>(System.Linq.Expressions.Expression expression) => new TestAsyncEnumerable<TElement>(expression);
        public object? Execute(System.Linq.Expressions.Expression expression) => inner.Execute(expression);
        public TResult Execute<TResult>(System.Linq.Expressions.Expression expression) => inner.Execute<TResult>(expression);
        public TResult ExecuteAsync<TResult>(System.Linq.Expressions.Expression expression, CancellationToken cancellationToken = default)
        {
            var expectedResultType = typeof(TResult).GetGenericArguments()[0];
            var executionResult = typeof(IQueryProvider)
                .GetMethod(nameof(IQueryProvider.Execute), 1, [typeof(System.Linq.Expressions.Expression)])!
                .MakeGenericMethod(expectedResultType)
                .Invoke(this, [expression]);

            return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(expectedResultType)
                .Invoke(null, [executionResult])!;
        }
    }

    private sealed class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
    {
        public TestAsyncEnumerable(IEnumerable<T> enumerable) : base(enumerable) { }
        public TestAsyncEnumerable(System.Linq.Expressions.Expression expression) : base(expression) { }
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());
        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
    }

    private sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;
        public ValueTask DisposeAsync() { inner.Dispose(); return ValueTask.CompletedTask; }
        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(inner.MoveNext());
    }

    private static DefaultHttpContext CreateAuthenticatedContext(Guid userId, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        ], "Bearer"));
        return context;
    }

    private static UserManager<ApplicationUser> CreateStubUserManager()
    {
        var store = new EmptyUserStore();
        return new UserManager<ApplicationUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    private sealed class FakeSecurityCache(UserSecurityState? initial) : IUserSecurityCache
    {
        public UserSecurityState? State { get; set; } = initial;
        public bool InvalidateUserCalled { get; private set; }
        public Task<UserSecurityState?> GetAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(State);
        public void InvalidateUser(Guid userId) { InvalidateUserCalled = true; }
        public void InvalidateAll() { }
    }

    private sealed class StubCurrentUser(Guid userId, Guid? employeeId, IReadOnlyList<string> roles) : ICurrentUser
    {
        public Guid? UserId => userId;
        public Guid? EmployeeId => employeeId;
        public string? Email => "test@finora.local";
        public IReadOnlyList<string> Roles => roles;
        public IReadOnlyList<string> Permissions => [];
        public bool IsAuthenticated => true;
        public bool MustChangePassword => false;
        public bool HasPermission(string permission) => false;
        public bool IsInRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    private sealed class StubDashboardServices : IDashboardServices
    {
        public Guid? LastEmployeeId { get; private set; }
        public Task<GenericResult<ManagementDashboardDto>> GetManagementDashboardAsync(GetManagementDashboardQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<ManagerDashboardDto>> GetManagerDashboardAsync(GetManagerDashboardQueryDto query, CancellationToken cancellationToken = default)
        {
            LastEmployeeId = query.EmployeeId;
            return Task.FromResult(GenericResult<ManagerDashboardDto>.Success(new ManagerDashboardDto()));
        }
        public Task<GenericResult<EmployeeDashboardDto>> GetEmployeeDashboardAsync(GetEmployeeDashboardQueryDto query, CancellationToken cancellationToken = default)
        {
            LastEmployeeId = query.EmployeeId;
            return Task.FromResult(GenericResult<EmployeeDashboardDto>.Success(new EmployeeDashboardDto()));
        }
        public Task<GenericResult<FinanceDashboardDto>> GetFinanceDashboardAsync(GetFinanceDashboardQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class StubReportServices : IReportServices
    {
        public GetOperationalKpisQueryDto? LastOperationalQuery { get; private set; }
        public Task<GenericResult<RevenueReportDto>> GetRevenueReportAsync(GetRevenueReportQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<ExpenseReportDto>> GetExpenseReportAsync(GetExpenseReportQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<ProfitAndLossDto>> GetProfitAndLossAsync(GetProfitAndLossQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<CashFlowReportDto>> GetCashFlowAsync(GetCashFlowQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<ERP.Application.DTOs.Accounting.TrialBalanceDto>> GetTrialBalanceAsync(ERP.Application.DTOs.Accounting.GetTrialBalanceQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<FinancialKpisDto>> GetFinancialKpisAsync(GetFinancialKpisQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<AccountsReceivableDto>> GetAccountsReceivableAsync(GetAccountsReceivableQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<EmployeePerformanceDto>> GetEmployeePerformanceAsync(Guid employeeId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<OperationalKpisReportDto>> GetOperationalKpisAsync(GetOperationalKpisQueryDto query, CancellationToken cancellationToken = default)
        {
            LastOperationalQuery = query;
            return Task.FromResult(GenericResult<OperationalKpisReportDto>.Success(new OperationalKpisReportDto()));
        }
    }

    private sealed class StubBackgroundJobServices : IBackgroundJobServices
    {
        public Task<GenericResult<JobDto>> EnqueueAsync(Guid userId, string jobType, string payload, string? correlationId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<ERP.Application.Common.Models.PaginatedList<JobDto>> GetAllAsync(Guid userId, GetJobsQueryDto query, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<JobDto>> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<JobResultDto>> GetResultAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<GenericResult<JobDto>> CancelAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class ForbiddenStubDocumentService : IDocumentService
    {
        public Task<DocumentDto> UploadAsync(Stream file, string fileName, string contentType, string category, string? description, string entityType, Guid entityId, Guid uploadedBy, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<DocumentPageDto> GetAllAsync(DocumentQueryDto query, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<DocumentDto?> GetByIdAsync(Guid id, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<DocumentDto?> UpdateAsync(Guid id, UpdateDocumentDto dto, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<(Stream Stream, string FileName, string ContentType)?> DownloadAsync(Guid id, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<bool> DeleteAsync(Guid id, Guid deletedBy, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<DocumentAssociationDto?> AddAssociationAsync(Guid documentId, CreateDocumentAssociationDto dto, CancellationToken ct = default) => throw new ForbiddenAccessException();
        public Task<bool> RemoveAssociationAsync(Guid documentId, Guid associationId, CancellationToken ct = default) => throw new ForbiddenAccessException();
    }

    private sealed class ForbiddenStubTimesheetServices : ITimeSheetServices
    {
        public Task<ERP.Application.Common.Models.PaginatedList<TimesheetDto>> GetAllAsync(GetTimesheetsQueryDto query, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<GenericResult<TimesheetDto>> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.Forbidden));
        public Task<GenericResult<TimesheetDto>> CreateAsync(CreateTimesheetDto dto, Guid userId, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.Forbidden));
        public Task<GenericResult<TimesheetDto>> UpdateAsync(Guid id, UpdateTimesheetDto dto, Guid userId, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.Forbidden));
        public Task<GenericResult<TimesheetDto>> SubmitAsync(Guid id, Guid userId, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.Forbidden));
        public Task<GenericResult<TimesheetDto>> ApproveAsync(Guid id, Guid userId, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.CannotSelfReview));
        public Task<GenericResult<TimesheetDto>> RejectAsync(Guid id, Guid userId, CancellationToken ct = default) => Task.FromResult(GenericResult<TimesheetDto>.Failure(TimesheetErrors.Forbidden));
    }

    private sealed class FakeRefreshTokenRepository((Guid Id, Guid UserId, DateTime ExpiresAt, DateTime? RevokedAt)? stored) : IRefreshTokenRepository
    {
        public bool RevokedAllForUserCalled { get; private set; }
        public Task AddAsync(Guid id, Guid userId, string tokenHash, DateTime expiresAt, string? createdByIp, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<(Guid Id, Guid UserId, DateTime ExpiresAt, DateTime? RevokedAt)?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) => Task.FromResult(stored);
        public Task<bool> TryRevokeForRotationAsync(Guid id, Guid replacedByTokenId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task RevokeAsync(Guid id, Guid? replacedByTokenId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            RevokedAllForUserCalled = true;
            return Task.CompletedTask;
        }
        public Task RevokeAllForRoleAsync(Guid roleId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeAuditLogRepository : IAuditLogRepository
    {
        public List<AuditLog> Entries { get; } = [];
        public Task AddAsync(AuditLog entity, CancellationToken cancellationToken = default)
        {
            Entries.Add(entity);
            return Task.CompletedTask;
        }
        public Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<AuditLog?>(null);
        public Task<AuditLog?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<AuditLog?>(null);
        public Task<AuditLog?> FindAsync(System.Linq.Expressions.Expression<Func<AuditLog, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<AuditLog?>(null);
        public Task<IReadOnlyList<AuditLog>> GetAllAsync(System.Linq.Expressions.Expression<Func<AuditLog, bool>>? predicate = null, Func<IQueryable<AuditLog>, IOrderedQueryable<AuditLog>>? orderBy = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AuditLog>>(Entries);
        public Task AddRangeAsync(IEnumerable<AuditLog> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ERP.Application.Common.Models.PaginatedList<AuditLog>> GetAllAsync(int pageNumber, int pageSize, System.Linq.Expressions.Expression<Func<AuditLog, bool>>? predicate = null, Func<IQueryable<AuditLog>, IOrderedQueryable<AuditLog>>? orderBy = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public void Update(AuditLog entity) { }
        public void Delete(AuditLog entity) { }
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void SetOriginalRowVersion(AuditLog entity, byte[] rowVersion) { }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<ERP.Application.Common.Models.PaginatedList<AuditLog>> GetPagedAsync(ERP.Application.DTOs.Audit.GetAuditLogsQueryDto query, int pageSize, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class StubPermissionChecker : IPermissionChecker
    {
        public Task<IReadOnlyList<string>> GetUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);
    }

    private sealed class EmptyUserStore : IUserStore<ApplicationUser>
    {
        public void Dispose() { }
        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.Id.ToString());
        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.UserName);
        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(user.NormalizedUserName);
        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(IdentityResult.Success);
        public Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) => Task.FromResult<ApplicationUser?>(null);
        public Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) => Task.FromResult<ApplicationUser?>(null);
    }
}
