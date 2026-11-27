using ERP.Application.Repositories.CRM;
using ERP.Application.Repositories.Dashboards;
using ERP.Application.Repositories.Reports;
using ERP.Infrastructure.Persistence.Repositories.Dashboards;
using ERP.Infrastructure.Persistence.Repositories.Reports;
using ERP.Application.Repositories.Audit;
using ERP.Infrastructure.Persistence.Context;
using ERP.Infrastructure.Persistence.Interceptors;
using ERP.Infrastructure.Persistence.Repositories.CRM;
using ERP.Infrastructure.Persistence.Repositories.Audit;
using ERP.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ERP.Application.Repositories.Operations;
using ERP.Infrastructure.Persistence.Repositories.Operations;
using ERP.Application.Services.Documents;
using ERP.Infrastructure.Services.Documents;
using ERP.Application.Repositories.Notifications;
using ERP.Application.Repositories.Services;
using ERP.Infrastructure.Persistence.Repositories.Notifications;
using ERP.Infrastructure.Persistence.Repositories.Services;

// Background Processing
using ERP.Application.Repositories.BackgroundProcessing;
using ERP.Infrastructure.Persistence.Repositories.BackgroundProcessing;

// Accounting & Idempotency
using ERP.Application.Common.Idempotency;
using ERP.Application.Repositories.Accounting;
using ERP.Infrastructure.Persistence;
using ERP.Infrastructure.Persistence.Repositories.Accounting;

namespace ERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FinoraDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("FinoraConnection"))
                .AddInterceptors(
                    new SoftDeleteInterceptor(),
                    new CreatedAtInterceptor(),
                    new ModifiedAtInterceptor()
                )
        );

        services.AddScoped<IEntitySeeding, AccountSeeding>();
        services.AddScoped<IEntitySeeding, ServiceSeeding>();
        services.AddScoped<IEntitySeeding, ExpenseCategorySeeding>();
        services.AddScoped<DatabaseSeeder>();

        services.AddScoped<ILeadRepository, LeadRepository>();
        services.AddScoped<IOpportunityRepository, OpportunityRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<ICrmActivityRepository, CrmActivityRepository>();

        services.AddScoped<IAssignmentRepository, AssignmentRepository>();
        services.AddScoped<ITaskItemRepository, TaskItemRepository>();

        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IDocumentService, DocumentService>();

        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IUserNotificationRepository, UserNotificationRepository>();

        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<IServiceContractRepository, ServiceContractRepository>();
        services.AddScoped<ITimeSheetRepository, TimeSheetRepository>();

        // Background Processing
        services.AddScoped<IBackgroundJobRepository, BackgroundJobRepository>();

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
