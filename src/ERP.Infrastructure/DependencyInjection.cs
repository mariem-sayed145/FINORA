using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Idempotency;

using ERP.Application.Repositories.Accounting;
using ERP.Application.Repositories.AI;
using ERP.Application.Repositories.Audit;
using ERP.Application.Repositories.BackgroundProcessing;
using ERP.Application.Repositories.Billing;
using ERP.Application.Repositories.CRM;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Expenses;
using ERP.Application.Repositories.Identity;
using ERP.Application.Repositories.Notifications;
using ERP.Application.Repositories.Operations;
using ERP.Application.Repositories.Organization;
using ERP.Application.Repositories.Reports;
using ERP.Application.Repositories.Services;

using ERP.Application.Services.Documents;
using ERP.Application.Services.Interfaces.Identity;

using ERP.Infrastructure.Identity;
using ERP.Infrastructure.Persistence;
using ERP.Infrastructure.Persistence.Context;
using ERP.Infrastructure.Persistence.Interceptors;

using ERP.Infrastructure.Persistence.Repositories.Accounting;
using ERP.Infrastructure.Persistence.Repositories.AI;
using ERP.Infrastructure.Persistence.Repositories.Audit;
using ERP.Infrastructure.Persistence.Repositories.BackgroundProcessing;
using ERP.Infrastructure.Persistence.Repositories.Billing;
using ERP.Infrastructure.Persistence.Repositories.CRM;
using ERP.Infrastructure.Persistence.Repositories.Dashboards;
using ERP.Infrastructure.Persistence.Repositories.Expenses;
using ERP.Infrastructure.Persistence.Repositories.Identity;
using ERP.Infrastructure.Persistence.Repositories.Notifications;
using ERP.Infrastructure.Persistence.Repositories.Operations;
using ERP.Infrastructure.Persistence.Repositories.Organization;
using ERP.Infrastructure.Persistence.Repositories.Reports;
using ERP.Infrastructure.Persistence.Repositories.Services;

using ERP.Infrastructure.Persistence.Seeding;
using ERP.Infrastructure.Services.Documents;
using ERP.Application.Abstractions.AI;
using ERP.Infrastructure.Services.AI;
using ERP.Infrastructure.Services.BackgroundProcessing;
using ERP.Infrastructure.Services.Identity;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDbContext<FinoraDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("FinoraConnection"))
                .AddInterceptors(
                    new SoftDeleteInterceptor(),
                    new CreatedAtInterceptor(),
                    new ModifiedAtInterceptor()
                )
        );

        // Identity
        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 8;
            options.User.RequireUniqueEmail = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<FinoraDbContext>()
        .AddDefaultTokenProviders();

        services.AddMemoryCache();
        services.AddHttpContextAccessor();

        // Identity Services
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IPermissionChecker, PermissionChecker>();
        services.AddScoped<IUserSecurityCache, UserSecurityCache>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IPermissionService, PermissionCatalogService>();

        // Seeding
        services.AddScoped<IEntitySeeding, AccountSeeding>();
        services.AddScoped<IEntitySeeding, ServiceSeeding>();
        services.AddScoped<IEntitySeeding, ExpenseCategorySeeding>();
        services.AddScoped<IEntitySeeding, ClientSeeding>();

        services.AddScoped<IEntitySeeding, DepartmentSeeding>();
        services.AddScoped<IEntitySeeding, EmployeeSeeding>();

        services.AddScoped<IEntitySeeding, IdentitySeeding>();
        services.AddScoped<IEntitySeeding, DemoUserSeeding>();

        services.AddScoped<DatabaseSeeder>();

        // CRM
        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<ICrmActivityRepository, CrmActivityRepository>();

        // Services & Contracts
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IServiceContractRepository, ServiceContractRepository>();

        // Operations
        services.AddScoped<IAssignmentRepository, AssignmentRepository>();
        services.AddScoped<ITaskItemRepository, TaskItemRepository>();
        services.AddScoped<ITimeSheetRepository, TimeSheetRepository>();

        // Documents
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentService, DocumentService>();

        // Notifications
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();

        // Audit
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        // Billing
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();
        services.AddScoped<IInvoiceLineRepository, InvoiceLineRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ICreditNoteRepository, CreditNoteRepository>();

        // Expenses
        services.AddScoped<IExpenseCategoryRepository, ExpenseCategoryRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();

        // Background Processing
        services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();
        services.AddScoped<IAiRequestRepository, AiRequestRepository>();
        services.AddHostedService<ReportGenerationWorker>();
        services.AddHttpClient<IGeminiTextGenerator, GeminiTextGenerator>();

        // Organization
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();

        // Dashboards & Reports
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        // Accounting
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();

        // Idempotency
        services.AddScoped<IIdempotentCommandRunner, IdempotentCommandRunner>();

        return services;
    }
}
