using ERP.Application.Abstractions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Infrastructure.AI;

public static class AiServiceCollectionExtensions
{
    /// <summary>Registers the AI provider chosen in configuration ("Ai:Provider"). Fake is the default.</summary>
    public static IServiceCollection AddAiProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var options = AiProviderOptions.From(configuration);
        services.AddSingleton(options);

        if (string.Equals(options.Provider, "OpenAiCompatible", StringComparison.OrdinalIgnoreCase))
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds + 5) };
            services.AddSingleton<IAiProvider>(new OpenAiCompatibleProvider(client, options));
        }
        else
        {
            services.AddSingleton<IAiProvider, FakeAiProvider>();
        }

        return services;
    }
}
