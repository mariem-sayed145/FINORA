using Microsoft.Extensions.Configuration;

namespace ERP.Infrastructure.AI;

/// <summary>Settings of the AI provider, read from the "Ai" section of the configuration. The key never goes in source control.</summary>
public sealed class AiProviderOptions
{
    /// <summary>"Fake" (default, no network) or "OpenAiCompatible".</summary>
    public string Provider { get; init; } = "Fake";
    public string BaseUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;

    public static AiProviderOptions From(IConfiguration configuration)
    {
        var timeout = int.TryParse(configuration["Ai:TimeoutSeconds"], out var seconds) && seconds > 0 ? seconds : 30;
        return new AiProviderOptions
        {
            Provider = configuration["Ai:Provider"] is { Length: > 0 } provider ? provider : "Fake",
            BaseUrl = configuration["Ai:BaseUrl"] ?? string.Empty,
            ApiKey = configuration["Ai:ApiKey"] ?? string.Empty,
            Model = configuration["Ai:Model"] ?? string.Empty,
            TimeoutSeconds = timeout
        };
    }
}
