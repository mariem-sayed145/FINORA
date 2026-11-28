using ERP.Application.Mapping.CRM;
using ERP.Application.Mapping.Services;
using ERP.Application.Services.Implementations.CRM;
using ERP.Application.Services.Implementations.Notifications;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Implementations.Organization;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Interfaces.Organization;
using Microsoft.Extensions.DependencyInjection;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ERP.Application.Services.Implementations.Dashboards;
using ERP.Application.Services.Interfaces.Dashboards;
using ERP.Application.Services.Implementations.Reports;
using ERP.Application.Services.Interfaces.Reports;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Implementations.Notifications;
using ERP.Application.Services.Implementations.Services;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Services.Interfaces.Services;
using ERP.Application.Mapping.Accounting;
using ERP.Application.Services.Implementations.Accounting;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Application.Services.Implementations.AI;
using ERP.Application.Services.Interfaces.AI;
using Microsoft.Extensions.DependencyInjection.Extensions;


namespace ERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<LeadMappingProfile>();
            cfg.AddProfile<OpportunityMappingProfile>();
            cfg.AddProfile<ClientMappingProfile>();
            cfg.AddProfile<ServiceMappingProfile>();
            cfg.AddProfile<ContractMappingProfile>();
            cfg.AddProfile<AccountMappingProfile>();
        });
        services.AddScoped<ILeadServices, LeadServices>();
        services.AddScoped<IOpportunityServices, OpportunityServices>();
        services.AddScoped<IClientServices, ClientServices>();
        services.AddScoped<ICrmActivityServices, CrmActivityServices>();
        services.AddScoped<IAssignmentServices, AssignmentServices>();
        services.AddScoped<ITaskItemServices, TaskItemServices>();
        services.AddScoped<INotificationServices, NotificationServices>();
        services.AddScoped<IServiceServices, ServiceServices>();
        services.AddScoped<IContractServices, ContractServices>();
        services.AddScoped<IServiceContractServices, ServiceContractServices>();
        services.AddScoped<ITimeSheetServices, TimeSheetServices>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDashboardServices, DashboardServices>();
        services.AddScoped<IReportServices, ReportServices>();
        services.AddScoped<IAccountServices, AccountServices>();
        services.AddScoped<IJournalEntryServices, JournalEntryServices>();
        services.AddScoped<IJournalEntryLineServices, JournalEntryLineServices>();
        services.AddScoped<ILedgerServices, LedgerServices>();
        services.AddScoped<IReconciliationServices, ReconciliationServices>();
        services.TryAddSingleton(new AiExecutionOptions());
        services.AddScoped<IAiAnalysisExecutor, AiAnalysisExecutor>();
        services.AddScoped<IAiRequestServices, AiRequestServices>();
        services.AddScoped<IAiContextBuilder, AiContextBuilder>();
        services.AddScoped<IAiJobProcessor, AiJobProcessor>();
        return services;
    }
}
