using ERP.Application.Mapping.Billing;
using ERP.Application.Mapping.CRM;
using ERP.Application.Mapping.Services;
using ERP.Application.Services.Implementations.CRM;
using ERP.Application.Services.Interfaces.CRM;
using Microsoft.Extensions.DependencyInjection;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Implementations.Notifications;
using ERP.Application.Services.Implementations.Services;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Services.Interfaces.Services;
using ERP.Application.Services.Implementations.Billing;
using ERP.Application.Services.Interfaces.Billing;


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
            cfg.AddProfile<InvoiceMappingProfile>();
            cfg.AddProfile<PaymentMappingProfile>();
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
        services.AddScoped<IInvoiceServices, InvoiceServices>();
        services.AddScoped<IPaymentServices, PaymentServices>();
        return services;
    }
}
