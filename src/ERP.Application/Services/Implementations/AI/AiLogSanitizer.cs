using System.Security.Cryptography;
using System.Text;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>
/// Describes text for the logs without exposing it. AI requests can contain financial data and free text, so the
/// log gets a length and a short fingerprint, never the text itself.
/// </summary>
public static class AiLogSanitizer
{
    public static string Describe(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "empty";

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return $"len={text.Length} id={Convert.ToHexString(hash)[..8]}";
    }
}
