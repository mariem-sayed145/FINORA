using ERP.Application.Common.Results;

namespace ERP.Application.Common.Idempotency;

/// <param name="Key">The Idempotency-Key header value.</param>
/// <param name="Operation">The command, for example "POST journal-entries/post".</param>
/// <param name="Payload">Text that identifies the request (target id and body). Different text under the same key means the key was reused.</param>
/// <param name="SuccessStatusCode">The HTTP status to return when the command succeeds (200 or 201).</param>
public sealed record IdempotencyRequest(string Key, string Operation, string Payload, int SuccessStatusCode);

/// <summary>The outcome of a command, and whether it is the stored first outcome sent again.</summary>
public sealed record IdempotentResult<T>(GenericResult<T> Result, bool Replayed, int StatusCode);

/// <summary>
/// Runs a financial command at most once per Idempotency-Key. The command and the stored key are saved in one
/// database transaction, so either both exist or neither does (spec section 9).
/// </summary>
public interface IIdempotentCommandRunner
{
    Task<IdempotentResult<T>> RunAsync<T>(
        IdempotencyRequest request,
        Func<CancellationToken, Task<GenericResult<T>>> command,
        CancellationToken cancellationToken = default);
}
