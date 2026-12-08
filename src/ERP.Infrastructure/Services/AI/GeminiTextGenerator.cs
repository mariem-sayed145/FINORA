using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ERP.Application.Abstractions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.Infrastructure.Services.AI;

/// <summary>Gemini Developer API adapter using the native generateContent REST endpoint.</summary>
public sealed class GeminiTextGenerator : IGeminiTextGenerator
{
    /// <summary>Gemini Developer API model used for advisory responses.</summary>
    public const string ModelName = "gemini-3.8-flash";
    private const string ApiEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/" + ModelName + ":generateContent";
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private readonly ILogger<GeminiTextGenerator> _logger;

    /// <summary>Creates the Gemini adapter using application configuration and a typed HTTP client.</summary>
    /// <param name="httpClient">HTTP client used for provider calls.</param>
    /// <param name="configuration">Configuration source containing <c>Gemini:ApiKey</c>.</param>
    /// <param name="logger">Logger that never receives credentials or prompt contents.</param>
    public GeminiTextGenerator(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiTextGenerator> logger)
    {
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(45);
        _apiKey = configuration["Gemini:ApiKey"];
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    /// <inheritdoc />
    public string Model => ModelName;

    /// <inheritdoc />
    public async Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new GeminiProviderUnavailableException();

        using var request = new HttpRequestMessage(HttpMethod.Post, ApiEndpoint);
        request.Headers.Add("x-goog-api-key", _apiKey);
        request.Content = JsonContent.Create(new
        {
            contents = new[] { new { role = "user", parts = new[] { new { text = prompt } } } },
            generationConfig = new { responseMimeType = "application/json", temperature = 0.2, maxOutputTokens = 2500 }
        });

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Gemini API request could not reach the provider.");
            throw new GeminiProviderUnavailableException();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Gemini API request timed out.");
            throw new GeminiProviderUnavailableException();
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
                throw new GeminiProviderUnavailableException();

            if (!response.IsSuccessStatusCode)
            {
                // Do not log or return the request, key, or upstream response body.
                _logger.LogWarning("Gemini API returned HTTP {StatusCode}.", (int)response.StatusCode);
                throw new GeminiInvalidResponseException();
            }

            try
            {
                using var document = await JsonDocument.ParseAsync(
                    await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
                var candidates = document.RootElement.GetProperty("candidates");
                var text = candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0
                    ? candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()
                    : null;
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }
            catch (Exception exception) when (exception is JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException)
            {
                _logger.LogWarning("Gemini returned a response with an unexpected JSON shape.");
            }

            throw new GeminiInvalidResponseException();
        }
    }
}

/// <summary>Raised when Gemini is not configured or cannot be reached.</summary>
public sealed class GeminiProviderUnavailableException : Exception { }

/// <summary>Raised when Gemini returns an unusable response.</summary>
public sealed class GeminiInvalidResponseException : Exception { }
