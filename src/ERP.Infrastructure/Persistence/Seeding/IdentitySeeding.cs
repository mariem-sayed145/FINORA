using System.Security.Cryptography;
using System.Text;
using ERP.Application.Abstractions.Identity;
using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ERP.Infrastructure.Persistence.Seeding;

public class IdentitySeeding : IEntitySeeding
{
    private readonly IServiceProvider _serviceProvider;

    public IdentitySeeding(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task SeedAsync(FinoraDbContext context, CancellationToken cancellationToken = default)
    {
        var roleManager = _serviceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = _serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var loggerFactory = _serviceProvider.GetService<ILoggerFactory>();
        var logger = loggerFactory?.CreateLogger<IdentitySeeding>();

        await SeedRolesAsync(roleManager);
        await SeedPermissionsAsync(context, cancellationToken);
        await SeedRolePermissionsAsync(context, roleManager, cancellationToken);
        await SeedAdminUserAsync(userManager);
        await CheckSingleRoleInvariantAsync(context, logger, cancellationToken);
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        var roles = new[]
        {
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                Name = RoleConstants.Admin,
                NormalizedName = "ADMIN",
                Description = "System administrator / CEO",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                Name = RoleConstants.Management,
                NormalizedName = "MANAGEMENT",
                Description = "CEO / Management",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                Name = RoleConstants.Finance,
                NormalizedName = "FINANCE",
                Description = "Finance team",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111104"),
                Name = RoleConstants.HR,
                NormalizedName = "HR",
                Description = "Human resources",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111105"),
                Name = RoleConstants.Sales,
                NormalizedName = "SALES",
                Description = "Sales team",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111106"),
                Name = RoleConstants.Manager,
                NormalizedName = "MANAGER",
                Description = "Department manager",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            },
            new ApplicationRole
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111107"),
                Name = RoleConstants.Employee,
                NormalizedName = "EMPLOYEE",
                Description = "Regular employee",
                IsSystemRole = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role.Name!))
                continue;

            var result = await roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed role '{role.Name}': " +
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task SeedPermissionsAsync(
        FinoraDbContext context,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // Preserve exact existing 16 GUIDs; assign deterministic GUIDs for new module permissions.
        var fixedIds = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
        {
            [PermissionConstants.Identity.UsersRead] = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            [PermissionConstants.Identity.UsersCreate] = Guid.Parse("22222222-2222-2222-2222-222222222202"),
            [PermissionConstants.Identity.UsersUpdate] = Guid.Parse("22222222-2222-2222-2222-222222222203"),
            [PermissionConstants.Identity.UsersDeactivate] = Guid.Parse("22222222-2222-2222-2222-222222222204"),
            [PermissionConstants.Identity.RolesRead] = Guid.Parse("22222222-2222-2222-2222-222222222205"),
            [PermissionConstants.Identity.RolesManage] = Guid.Parse("22222222-2222-2222-2222-222222222206"),
            [PermissionConstants.Identity.PermissionsRead] = Guid.Parse("22222222-2222-2222-2222-222222222207"),
            [PermissionConstants.Identity.PermissionsAssign] = Guid.Parse("22222222-2222-2222-2222-222222222208"),

            [PermissionConstants.Organization.DepartmentsRead] = Guid.Parse("22222222-2222-2222-2222-222222222301"),
            [PermissionConstants.Organization.DepartmentsCreate] = Guid.Parse("22222222-2222-2222-2222-222222222302"),
            [PermissionConstants.Organization.DepartmentsUpdate] = Guid.Parse("22222222-2222-2222-2222-222222222303"),
            [PermissionConstants.Organization.DepartmentsActivate] = Guid.Parse("22222222-2222-2222-2222-222222222304"),
            [PermissionConstants.Organization.EmployeesRead] = Guid.Parse("22222222-2222-2222-2222-222222222305"),
            [PermissionConstants.Organization.EmployeesCreate] = Guid.Parse("22222222-2222-2222-2222-222222222306"),
            [PermissionConstants.Organization.EmployeesUpdate] = Guid.Parse("22222222-2222-2222-2222-222222222307"),
            [PermissionConstants.Organization.EmployeesActivate] = Guid.Parse("22222222-2222-2222-2222-222222222308"),
        };

        var existingCodes = (await context.Permissions
            .Select(p => p.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newPermissions = new List<Permission>();
        foreach (var code in PermissionConstants.All)
        {
            if (existingCodes.Contains(code))
                continue;

            var parts = code.Split('.');
            var module = parts[0];
            var displayName = string.Join(" ", parts);
            var id = fixedIds.TryGetValue(code, out var knownId)
                ? knownId
                : CreateDeterministicGuid(code);

            newPermissions.Add(new Permission
            {
                Id = id,
                Code = code,
                Name = displayName,
                Module = module,
                CreatedAt = now
            });
        }

        if (newPermissions.Count > 0)
        {
            await context.Permissions.AddRangeAsync(newPermissions, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedRolePermissionsAsync(
        FinoraDbContext context,
        RoleManager<ApplicationRole> roleManager,
        CancellationToken cancellationToken)
    {
        var allPermissions = await context.Permissions
            .ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        // 1) Admin (CEO): receives ALL cataloged permissions across every module (§3.3).
        await EnsureRoleHasPermissionsAsync(
            context, roleManager, RoleConstants.Admin, allPermissions.Keys, allPermissions, cancellationToken);

        // 2) Confirmed BRD / SRS / API Spec §33 non-TBD baseline mappings ONLY.
        // Any permission marked (TBD) for a non-Admin role is intentionally left unassigned
        // and documented in the remediation report so no unapproved rules are invented.
        var confirmedMappings = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [RoleConstants.Management] =
            [
                // Services Catalog (Spec E061-E066: Management)
                PermissionConstants.Services.CatalogRead,
                PermissionConstants.Services.CatalogCreate,
                PermissionConstants.Services.CatalogUpdate,
                PermissionConstants.Services.CatalogActivate,
                // Contracts lifecycle (Spec E071-E075: Sales, Management)
                PermissionConstants.Services.ContractsActivate,
                PermissionConstants.Services.ContractsSuspend,
                PermissionConstants.Services.ContractsComplete,
                PermissionConstants.Services.ContractsTerminate,
                // Operations Assignments creation, manager assignment & lifecycle hold/resume/cancel (Spec E084, E086, E087-E089)
                PermissionConstants.Operations.AssignmentsCreate,
                PermissionConstants.Operations.AssignmentsAssignManager,
                PermissionConstants.Operations.AssignmentsManageLifecycle,
                // Documents read oversight incl. financial receipts (Spec E102/103/105 & SRS-DOC-003)
                PermissionConstants.Documents.Read,
                // Accounting, Billing, Expense Categories (Spec E135, E146, E148, E152, E165-E168)
                PermissionConstants.Accounting.AccountsRead,
                PermissionConstants.Accounting.JournalEntriesRead,
                PermissionConstants.Accounting.LedgerRead,
                PermissionConstants.Accounting.BalancesRead,
                PermissionConstants.Accounting.TrialBalanceRead,
                PermissionConstants.Billing.InvoicesRead,
                PermissionConstants.Billing.PaymentsRead,
                PermissionConstants.Expenses.CategoriesRead,
                // Reports & Management Dashboard (Spec E170-E173, E175, E177, E178, E180)
                PermissionConstants.Reports.RevenueRead,
                PermissionConstants.Reports.Generate,
                PermissionConstants.Reports.ExpensesRead,
                PermissionConstants.Reports.ProfitAndLossRead,
                PermissionConstants.Reports.CashFlowRead,
                PermissionConstants.Reports.FinancialKpisRead,
                PermissionConstants.Reports.AccountsReceivableRead,
                PermissionConstants.Reports.OperationalKpisRead,
                PermissionConstants.Performance.Read,
                PermissionConstants.Ai.FinancialAnalysisRequest,
                PermissionConstants.Ai.AnomalyDetectionRequest,
                PermissionConstants.Ai.CashFlowForecastRequest,
                PermissionConstants.Ai.ReportSummaryRequest,
                PermissionConstants.Ai.Read,
                PermissionConstants.Dashboards.ManagementRead,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ],
            [RoleConstants.Finance] =
            [
                // CRM Clients view (Spec E051, E053: Sales, Finance (view))
                PermissionConstants.Crm.ClientsRead,
                // Documents on financial/contract/expense parents (Spec E101, E102, E103, E105, E107, E108)
                PermissionConstants.Documents.Read,
                PermissionConstants.Documents.Upload,
                PermissionConstants.Documents.Associate,
                // Accounting, Billing, Expenses (Spec E116-E169)
                PermissionConstants.Accounting.AccountsRead,
                PermissionConstants.Accounting.AccountsManage,
                PermissionConstants.Accounting.JournalEntriesRead,
                PermissionConstants.Accounting.JournalEntriesCreate,
                PermissionConstants.Accounting.JournalEntriesUpdate,
                PermissionConstants.Accounting.JournalEntriesDelete,
                PermissionConstants.Accounting.JournalEntriesPost,
                PermissionConstants.Accounting.JournalEntriesReverse,
                PermissionConstants.Accounting.LedgerRead,
                PermissionConstants.Accounting.BalancesRead,
                PermissionConstants.Accounting.TrialBalanceRead,
                PermissionConstants.Accounting.Reconcile,
                PermissionConstants.Billing.InvoicesRead,
                PermissionConstants.Billing.InvoicesCreate,
                PermissionConstants.Billing.InvoicesUpdate,
                PermissionConstants.Billing.InvoicesIssue,
                PermissionConstants.Billing.InvoicesCancel,
                PermissionConstants.Billing.InvoicesCredit,
                PermissionConstants.Billing.PaymentsRead,
                PermissionConstants.Billing.PaymentsRecord,
                PermissionConstants.Billing.PaymentsReverse,
                PermissionConstants.Expenses.CategoriesRead,
                PermissionConstants.Expenses.CategoriesManage,
                PermissionConstants.Expenses.Read,
                PermissionConstants.Expenses.Create,
                PermissionConstants.Expenses.Update,
                PermissionConstants.Expenses.Review,
                PermissionConstants.Reports.RevenueRead,
                PermissionConstants.Reports.Generate,
                PermissionConstants.Reports.ExpensesRead,
                PermissionConstants.Reports.ProfitAndLossRead,
                PermissionConstants.Reports.CashFlowRead,
                PermissionConstants.Reports.TrialBalanceRead,
                PermissionConstants.Reports.AccountsReceivableRead,
                PermissionConstants.Ai.FinancialAnalysisRequest,
                PermissionConstants.Ai.AnomalyDetectionRequest,
                PermissionConstants.Ai.CashFlowForecastRequest,
                PermissionConstants.Ai.Read,
                PermissionConstants.Dashboards.FinanceRead,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ],
            [RoleConstants.HR] =
            [
                PermissionConstants.Organization.DepartmentsRead,
                PermissionConstants.Organization.DepartmentsCreate,
                PermissionConstants.Organization.DepartmentsUpdate,
                PermissionConstants.Organization.DepartmentsActivate,
                PermissionConstants.Organization.EmployeesRead,
                PermissionConstants.Organization.EmployeesCreate,
                PermissionConstants.Organization.EmployeesUpdate,
                PermissionConstants.Organization.EmployeesActivate,
                PermissionConstants.Operations.TasksRead,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ],
            [RoleConstants.Sales] =
            [
                PermissionConstants.Crm.LeadsRead,
                PermissionConstants.Crm.LeadsCreate,
                PermissionConstants.Crm.LeadsUpdate,
                PermissionConstants.Crm.LeadsQualify,
                PermissionConstants.Crm.OpportunitiesRead,
                PermissionConstants.Crm.OpportunitiesCreate,
                PermissionConstants.Crm.OpportunitiesUpdate,
                PermissionConstants.Crm.OpportunitiesMoveStage,
                PermissionConstants.Crm.OpportunitiesClose,
                PermissionConstants.Crm.OpportunitiesConvert,
                PermissionConstants.Crm.ClientsRead,
                PermissionConstants.Crm.ClientsCreate,
                PermissionConstants.Crm.ClientsUpdate,
                PermissionConstants.Crm.ClientsActivate,
                PermissionConstants.Crm.ActivitiesRead,
                PermissionConstants.Crm.ActivitiesCreate,
                // Contracts & Contracted Services (Spec E067-E082; Services.Catalog.Read omitted as TBD)
                PermissionConstants.Services.ContractsRead,
                PermissionConstants.Services.ContractsCreate,
                PermissionConstants.Services.ContractsUpdate,
                PermissionConstants.Services.ContractsActivate,
                PermissionConstants.Services.ContractsSuspend,
                PermissionConstants.Services.ContractsComplete,
                PermissionConstants.Services.ContractsTerminate,
                PermissionConstants.Services.ContractServicesRead,
                PermissionConstants.Services.ContractServicesManage,
                // Documents read on accessible CRM/Contract parents (Spec E102/103/105)
                PermissionConstants.Documents.Read,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ],
            [RoleConstants.Manager] =
            [
                PermissionConstants.Operations.AssignmentsRead,
                PermissionConstants.Operations.AssignmentsManageLifecycle,
                PermissionConstants.Operations.AssignmentsComplete,
                PermissionConstants.Operations.TasksRead,
                PermissionConstants.Organization.EmployeesRead,
                PermissionConstants.Operations.TasksCreate,
                PermissionConstants.Operations.TasksUpdate,
                PermissionConstants.Operations.TasksAssign,
                PermissionConstants.Operations.TasksUpdateStatus,
                PermissionConstants.Operations.WorkloadRead,
                // Timesheets team review/read only (Create/Update/Submit omitted: Employee-only per Spec E109/112/113)
                PermissionConstants.Operations.TimesheetsRead,
                PermissionConstants.Operations.TimesheetsReview,
                PermissionConstants.Documents.Read,
                PermissionConstants.Documents.Upload,
                PermissionConstants.Documents.Update,
                PermissionConstants.Documents.Associate,
                PermissionConstants.Documents.Delete,
                PermissionConstants.Reports.OperationalKpisRead,
                PermissionConstants.Dashboards.ManagerRead,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ],
            [RoleConstants.Employee] =
            [
                PermissionConstants.Operations.TasksRead,
                PermissionConstants.Operations.TasksUpdateStatus,
                PermissionConstants.Operations.TimesheetsRead,
                PermissionConstants.Operations.TimesheetsCreate,
                PermissionConstants.Operations.TimesheetsUpdate,
                PermissionConstants.Operations.TimesheetsSubmit,
                PermissionConstants.Documents.Read,
                PermissionConstants.Documents.Upload,
                PermissionConstants.Documents.Update,
                PermissionConstants.Documents.Associate,
                PermissionConstants.Documents.Delete,
                PermissionConstants.Dashboards.EmployeeRead,
                PermissionConstants.Jobs.Read,
                PermissionConstants.Jobs.Cancel
            ]
        };

        foreach (var (roleName, permCodes) in confirmedMappings)
        {
            await EnsureRoleHasPermissionsAsync(
                context, roleManager, roleName, permCodes, allPermissions, cancellationToken);
        }
    }

    private static async Task EnsureRoleHasPermissionsAsync(
        FinoraDbContext context,
        RoleManager<ApplicationRole> roleManager,
        string roleName,
        IEnumerable<string> targetCodes,
        IReadOnlyDictionary<string, Guid> permissionIdsByCode,
        CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByNameAsync(roleName);
        if (role is null)
            return;

        var desiredIds = targetCodes
            .Where(permissionIdsByCode.ContainsKey)
            .Select(code => permissionIdsByCode[code])
            .Distinct()
            .ToList();

        var existingIds = await context.RolePermissions
            .Where(rp => rp.RoleId == role.Id)
            .Select(rp => rp.PermissionId)
            .ToListAsync(cancellationToken);

        var missing = desiredIds
            .Except(existingIds)
            .Select(permissionId => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId
            })
            .ToList();

        if (missing.Count > 0)
        {
            await context.RolePermissions.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager)
    {
        const string adminEmail = "admin@finora.local";
        const string adminPassword = "Admin@12345"; // للتطوير فقط

        var existing = await userManager.FindByEmailAsync(adminEmail);

        if (existing is null)
        {
            var admin = new ApplicationUser
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Status = "Active",
                MustChangePassword = false,
                LockoutEnabled = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to seed admin: " +
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }

            existing = admin;
        }

        // Only assign Admin role if the seeded user has no roles yet (do not add duplicate/multiple roles).
        var existingRoles = await userManager.GetRolesAsync(existing);
        if (existingRoles.Count == 0)
        {
            var roleResult = await userManager.AddToRoleAsync(existing, RoleConstants.Admin);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Failed to assign Admin role: " +
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task CheckSingleRoleInvariantAsync(
        FinoraDbContext context,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        if (logger is null)
            return;

        var roleViolations = await context.Users
            .Where(u => !u.IsDeleted)
            .Select(u => new
            {
                u.Id,
                RoleCount = context.Set<IdentityUserRole<Guid>>().Count(ur => ur.UserId == u.Id)
            })
            .Where(x => x.RoleCount != 1)
            .ToListAsync(cancellationToken);

        foreach (var entry in roleViolations)
        {
            logger.LogWarning(
                "Single-role invariant violation detected for User {UserId} ({RoleCount} roles assigned; expected exactly 1). Authorization will deny access until remediated.",
                entry.Id,
                entry.RoleCount);
        }
    }

    private static Guid CreateDeterministicGuid(string input)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"FINORA:PERMISSION:{input.ToUpperInvariant()}"));
        var bytes = new byte[16];
        Array.Copy(hash, bytes, 16);
        return new Guid(bytes);
    }
}
