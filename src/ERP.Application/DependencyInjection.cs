using ERP.Application.Mapping.CRM;
using ERP.Application.Services.Implementations.CRM;
using ERP.Application.Services.Implementations.Notifications;
using ERP.Application.Services.Implementations.Operations;
using ERP.Application.Services.Implementations.Organization;
using ERP.Application.Services.Interfaces.CRM;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Application.Services.Interfaces.Operations;
using ERP.Application.Services.Interfaces.Organization;
using Microsoft.Extensions.DependencyInjection;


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
        });
        services.AddScoped<ILeadServices, LeadServices>();
        services.AddScoped<IOpportunityServices, OpportunityServices>();
        services.AddScoped<IClientServices, ClientServices>();
        services.AddScoped<ICrmActivityServices, CrmActivityServices>();
        services.AddScoped<IAssignmentServices, AssignmentServices>();
        services.AddScoped<ITaskItemServices, TaskItemServices>();
        services.AddScoped<INotificationServices, NotificationServices>();
        services.AddScoped<ITimeSheetServices, TimeSheetServices>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IEmployeeService, EmployeeService>();

        return services;
    }
}
