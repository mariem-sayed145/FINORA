namespace ERP.Application.Abstractions.AI;

/// <summary>Calls the configured Gemini text generation model. Keys remain inside the Infrastructure adapter.</summary>
public interface IGeminiTextGenerator
{
    /// <summary>Gets whether a Gemini API key is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Gets the configured model identifier.</summary>
    string Model { get; }

    /// <summary>Generates a JSON-formatted response from the configured Gemini model.</summary>
    /// <param name="prompt">The prompt to send to the model.</param>
    /// <param name="cancellationToken">Cancels the provider request.</param>
    /// <returns>The model's JSON text.</returns>
    Task<string> GenerateJsonAsync(string prompt, CancellationToken cancellationToken = default);
}
