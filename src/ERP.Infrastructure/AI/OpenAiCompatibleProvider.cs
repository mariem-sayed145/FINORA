using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ERP.Application.Abstractions.AI;

namespace ERP.Infrastructure.AI;

/// <summary>
/// Talks to any service that offers the OpenAI "chat/completions" API. Errors carry no prompt and no answer text.
/// </summary>
public sealed class OpenAiCompatibleProvider : IAiProvider
{
    private readonly HttpClient _client;
    private readonly AiProviderOptions _options;

    public OpenAiCompatibleProvider(HttpClient client, AiProviderOptions options)
    {
        _client = client;
        _options = options;
    }

    public string Name => "OpenAiCompatible";

    public async Task<AiProviderResponse> CompleteAsync(AiProviderRequest request, CancellationToken cancellationToken = default)
    {
        var body = JsonSerializer.Serialize(new
        {
            model = _options.Model,
            temperature = 0,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = request.SystemPrompt },
                new { role = "user", content = request.UserContent }
            }
        });

        using var message = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl.TrimEnd('/') + "/chat/completions")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        HttpResponseMessage response;
        try
        {
            response = await _client.SendAsync(message, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiProviderException(AiProviderFailure.Timeout, "The AI provider did not answer in time.");
        }
        catch (HttpRequestException exception)
        {
            throw new AiProviderException(AiProviderFailure.Unavailable, "The AI provider could not be reached.", exception);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new AiProviderException(AiProviderFailure.RateLimited, "The AI provider is rate limiting requests.");

            if ((int)response.StatusCode >= 500)
                throw new AiProviderException(AiProviderFailure.Unavailable, $"The AI provider failed with status {(int)response.StatusCode}.");

            if (!response.IsSuccessStatusCode)
                throw new AiProviderException(AiProviderFailure.Rejected, $"The AI provider rejected the request with status {(int)response.StatusCode}.");

            try
            {
                var text = await response.Content.ReadAsStringAsync(cancellationToken);
                using var document = JsonDocument.Parse(text);
                var root = document.RootElement;
                var content = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                if (string.IsNullOrWhiteSpace(content))
                    throw new AiProviderException(AiProviderFailure.InvalidResponse, "The AI provider returned an empty answer.");

                var model = root.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String
                    ? m.GetString() ?? _options.Model
                    : _options.Model;
                return new AiProviderResponse(content, model);
            }
            catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                throw new AiProviderException(AiProviderFailure.InvalidResponse, "The AI provider returned an unreadable answer.");
            }
        }
    }
}
