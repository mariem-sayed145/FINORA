using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Idempotency;
using ERP.Application.Common.Results;
using ERP.Domain.Entities.Idempotency;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence;

public sealed class IdempotentCommandRunner : IIdempotentCommandRunner
{
    private readonly FinoraDbContext _context;
    private readonly TimeProvider _clock;
    private readonly ICurrentUser _currentUser;

    public IdempotentCommandRunner(FinoraDbContext context, TimeProvider clock, ICurrentUser currentUser)
    {
        _context = context;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task<IdempotentResult<T>> RunAsync<T>(
        IdempotencyRequest request,
        Func<CancellationToken, Task<GenericResult<T>>> command,
        CancellationToken cancellationToken = default)
    {
        var key = request.Key.Trim();
        if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            return Failed<T>(IdempotencyErrors.AuthenticatedUserRequired, 401);

        var scope = $"user:{_currentUser.UserId.Value:D}";
        var hash = Hash(request.Payload);

        // 1. Seen before? Same request returns the first outcome, a different request is an error.
        var existing = await _context.IdempotencyKeys
            .AsNoTracking()
            .FirstOrDefaultAsync(
                stored => stored.Scope == scope && stored.Operation == request.Operation && stored.Key == key,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.RequestHash != hash)
                return Failed<T>(IdempotencyErrors.KeyReused);

            var data = JsonSerializer.Deserialize<T>(existing.ResponseBody);
            return data is null
                ? Failed<T>(IdempotencyErrors.InProgress)
                : new IdempotentResult<T>(GenericResult<T>.Success(data), true, existing.StatusCode);
        }

        // 2. First time: run the command and store the key in the same transaction.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var result = await command(cancellationToken);
        if (!result.IsSuccess || result.Data is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new IdempotentResult<T>(result, false, request.SuccessStatusCode);
        }

        _context.IdempotencyKeys.Add(new IdempotencyKey
        {
            Key = key,
            Scope = scope,
            Operation = request.Operation,
            RequestHash = hash,
            StatusCode = request.SuccessStatusCode,
            ResponseBody = JsonSerializer.Serialize(result.Data),
            CreatedAt = _clock.GetUtcNow().UtcDateTime
        });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request with the same key was saved first (unique index). Nothing of ours is kept.
            await transaction.RollbackAsync(cancellationToken);
            return Failed<T>(IdempotencyErrors.InProgress);
        }

        return new IdempotentResult<T>(result, false, request.SuccessStatusCode);
    }

    private static IdempotentResult<T> Failed<T>(string error, int statusCode = 409) =>
        new(GenericResult<T>.Failure(error), false, statusCode);

    private static string Hash(string payload) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
}
