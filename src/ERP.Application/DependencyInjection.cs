using Microsoft.Extensions.DependencyInjection;

namespace ERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Application layer service registrations (MediatR, FluentValidation, Behaviors, etc.) will be added in subsequent phases.
        return services;
    }
}
