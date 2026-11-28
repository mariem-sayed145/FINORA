namespace ERP.Application.Abstractions.AI;

/// <summary>What the provider is asked. The system prompt holds the rules, the user content holds the data.</summary>
public sealed record AiProviderRequest(string SystemPrompt, string UserContent);

/// <summary>The raw text the model answered with, and the model that answered.</summary>
public sealed record AiProviderResponse(string Content, string Model);

public enum AiProviderFailure
{
    /// <summary>The provider could not be reached or answered with a server error.</summary>
    Unavailable,

    /// <summary>The call took too long.</summary>
    Timeout,

    /// <summary>The provider asked us to slow down (HTTP 429).</summary>
    RateLimited,

    /// <summary>The provider answered, but not with something we can read.</summary>
    InvalidResponse,

    /// <summary>The provider refused the request (bad key, bad request). Trying again will not help.</summary>
    Rejected
}

/// <summary>Raised by a provider. The message never contains the prompt or the answer.</summary>
public sealed class AiProviderException : Exception
{
    public AiProviderException(AiProviderFailure failure, string message, Exception? inner = null)
        : base(message, inner)
    {
        Failure = failure;
    }

    public AiProviderFailure Failure { get; }

    /// <summary>A failure that may go away when the call is repeated.</summary>
    public bool IsTransient => Failure is AiProviderFailure.Unavailable
        or AiProviderFailure.Timeout
        or AiProviderFailure.RateLimited;
}

/// <summary>
/// The only way the application talks to an AI model. Everything about a specific vendor lives behind it
/// (slide: AI Provider Abstraction using IAiProvider).
/// </summary>
public interface IAiProvider
{
    string Name { get; }

    Task<AiProviderResponse> CompleteAsync(AiProviderRequest request, CancellationToken cancellationToken = default);
}
