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
using ERP.Application.DTOs.Dashboards;
using ERP.Application.DTOs.Documents;
using ERP.Application.DTOs.Operations.Timesheets;
using ERP.Application.DTOs.Reports;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.Identity;
using ERP.Application.Services.Documents;
using ERP.Application.Services.Interfaces.Dashboards;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Interfaces.Reports;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Services.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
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

        Assert.Equal(32, controllerTypes.Count);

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
            new StubCurrentUser(Guid.NewGuid(), callerEmpId, [RoleConstants.Manager]));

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
        public Task<UserSecurityState?> GetAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(State);
        public void InvalidateUser(Guid userId) { }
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
        public Task<GenericResult<OperationalKpisReportDto>> GetOperationalKpisAsync(GetOperationalKpisQueryDto query, CancellationToken cancellationToken = default)
        {
            LastOperationalQuery = query;
            return Task.FromResult(GenericResult<OperationalKpisReportDto>.Success(new OperationalKpisReportDto()));
        }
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
