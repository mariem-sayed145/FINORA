using ERP.Application.Abstractions.AI;

namespace ERP.Infrastructure.AI;

/// <summary>Offline provider for development and tests. Its answer is fixed and contains no numbers.</summary>
public sealed class FakeAiProvider : IAiProvider
{
    public string Name => "Fake";

    public Task<AiProviderResponse> CompleteAsync(AiProviderRequest request, CancellationToken cancellationToken = default)
    {
        const string answer =
            "{\"summary\":\"This is a placeholder commentary from the offline test provider.\"," +
            "\"recommendations\":[\"Review the calculated facts above.\",\"Connect a real AI provider to get real commentary.\"]}";

        return Task.FromResult(new AiProviderResponse(answer, "fake-model"));
    }
}
