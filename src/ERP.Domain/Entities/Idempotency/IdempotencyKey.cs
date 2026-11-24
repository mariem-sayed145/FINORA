using ERP.Domain.Common;

namespace ERP.Domain.Entities.Idempotency;

/// <summary>
/// Remembers the outcome of a financial command that was sent with an Idempotency-Key header, so sending the
/// same request again returns the first result instead of repeating the money movement (spec section 9).
/// </summary>
public class IdempotencyKey : Entity
{
    /// <summary>The key the client sent (8 to 128 characters).</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Who sent it. Keys are unique per user and operation. Until authentication exists this is "anonymous".</summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>The command, for example "POST journal-entries/post".</summary>
    public string Operation { get; set; } = string.Empty;

    /// <summary>SHA-256 of the request (target id and body). A different hash under the same key means the key was reused.</summary>
    public string RequestHash { get; set; } = string.Empty;

    /// <summary>HTTP status of the first outcome (200 or 201).</summary>
    public int StatusCode { get; set; }

    /// <summary>The first response body, as JSON, so it can be returned again unchanged.</summary>
    public string ResponseBody { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
