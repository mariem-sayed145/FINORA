using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Infrastructure layer service registrations (EF Core, Repositories, Caching, SignalR, Identity, AI, etc.) will be added in subsequent phases.
        return services;
    }
}
