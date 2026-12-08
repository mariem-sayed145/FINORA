using ERP.Application.Mapping.Accounting;
using ERP.Application.Mapping.Billing;
using ERP.Application.Mapping.BackgroundProcessing;
using ERP.Application.Mapping.CRM;
using ERP.Application.Mapping.Expenses;
using ERP.Application.Mapping.Services;

using ERP.Application.Services.Implementations.Accounting;
using ERP.Application.Services.Implementations.AI;
using ERP.Application.Services.Implementations.Audit;
using ERP.Application.Services.Implementations.BackgroundProcessing;
using ERP.Application.Services.Implementations.Billing;
using ERP.Application.Services.Implementations.CRM;
using ERP.Application.Services.Implementations.Dashboards;
using ERP.Application.Services.Implementations.Expenses;
using ERP.Application.Services.Implementations.Notifications;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Implementations.Organization;
using ERP.Application.Services.Implementations.Reports;
using ERP.Application.Services.Implementations.Services;

using ERP.Application.Services.Interfaces.Accounting;
using ERP.Application.Services.Interfaces.AI;
using ERP.Application.Services.Interfaces.Audit;
using ERP.Application.Services.Interfaces.BackgroundProcessing;
using ERP.Application.Services.Interfaces.Billing;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Application.Services.Interfaces.Dashboards;
using ERP.Application.Services.Interfaces.Expenses;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Interfaces.Organization;
using ERP.Application.Services.Interfaces.Reports;
using ERP.Application.Services.Interfaces.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        // AutoMapper
        services.AddAutoMapper(cfg =>
        {
            // CRM
            cfg.AddProfile<LeadMappingProfile>();
            cfg.AddProfile<OpportunityMappingProfile>();
            cfg.AddProfile<ClientMappingProfile>();

            // Services & Contracts
            cfg.AddProfile<ServiceMappingProfile>();
            cfg.AddProfile<ContractMappingProfile>();

            // Billing
            cfg.AddProfile<InvoiceMappingProfile>();
            cfg.AddProfile<PaymentMappingProfile>();

            // Expenses
            cfg.AddProfile<ExpenseCategoryMappingProfile>();
            cfg.AddProfile<ExpenseMappingProfile>();

            // Background Processing
            cfg.AddProfile<BackgroundJobMappingProfile>();

            // Accounting
            cfg.AddProfile<AccountMappingProfile>();
        });

        // CRM
        services.AddScoped<ILeadServices, LeadServices>();
        services.AddScoped<IOpportunityServices, OpportunityServices>();
        services.AddScoped<IClientServices, ClientServices>();
        services.AddScoped<ICrmActivityServices, CrmActivityServices>();

        // Services & Contracts
        services.AddScoped<IServiceServices, ServiceServices>();
        services.AddScoped<IContractServices, ContractServices>();
        services.AddScoped<IServiceContractServices, ServiceContractServices>();

        // Operations
        services.AddScoped<IAssignmentServices, AssignmentServices>();
        services.AddScoped<ITaskItemServices, TaskItemServices>();
        services.AddScoped<ITimeSheetServices, TimeSheetServices>();

        // Notifications
        services.AddScoped<INotificationServices, NotificationServices>();
        services.AddScoped<IAiRequestServices, AiRequestServices>();

        // Organization
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();

        // Dashboards & Reports
        services.AddScoped<IDashboardServices, DashboardServices>();
        services.AddScoped<IReportServices, ReportServices>();

        // Billing
        services.AddScoped<IInvoiceServices, InvoiceServices>();
        services.AddScoped<IInvoiceJournalTraceService, InvoiceJournalTraceService>();
        services.AddScoped<IPaymentServices, PaymentServices>();

        // Expenses
        services.AddScoped<IExpenseCategoryServices, ExpenseCategoryServices>();
        services.AddScoped<IExpenseServices, ExpenseServices>();

        // Audit
        services.AddScoped<IAuditLogServices, AuditLogServices>();

        // Background Processing
        services.AddScoped<IBackgroundJobServices, BackgroundJobServices>();

        // Accounting
        services.AddScoped<IAccountServices, AccountServices>();
        services.AddScoped<IJournalEntryServices, JournalEntryServices>();
        services.AddScoped<IJournalEntryLineServices, JournalEntryLineServices>();
        services.AddScoped<ILedgerServices, LedgerServices>();
        services.AddScoped<IReconciliationServices, ReconciliationServices>();

        // Time Provider
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
