using ERP.Application.Common.Idempotency;
using ERP.Application.Common.Results;
using ERP.Domain.Entities.Accounting;

namespace ERP.UnitTests;

/// <summary>Small builders shared by the journal entry tests.</summary>
internal static class JournalTestData
{
    public static readonly byte[] RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
    public static readonly string CurrentVersion = Convert.ToBase64String(RowVersion);
    public static readonly string StaleVersion = Convert.ToBase64String(new byte[] { 9, 9, 9, 9, 9, 9, 9, 9 });

    public static readonly DateTimeOffset Now = new(2026, 11, 9, 10, 0, 0, TimeSpan.Zero);

    public static Account NewAccount(string code = "1100", bool isActive = true) => new()
    {
        Code = code,
        Name = "Account " + code,
        AccountType = "Asset",
        IsActive = isActive
    };

    public static JournalEntryLine NewLine(
        Account account,
        decimal debit,
        decimal credit,
        int lineNumber) => new()
    {
        AccountId = account.Id,
        Account = account,
        LineNumber = lineNumber,
        Debit = debit,
        Credit = credit
    };

    /// <summary>A balanced Draft entry of 500 between two active accounts.</summary>
    public static JournalEntry NewDraft(string status = "Draft", string sourceType = "Manual")
    {
        var cash = NewAccount("1100");
        var revenue = NewAccount("4100");

        var entry = new JournalEntry
        {
            EntryNumber = "JE-000001",
            EntryDate = new DateOnly(2026, 11, 9),
            Status = status,
            SourceType = sourceType,
            RowVersion = (byte[])RowVersion.Clone()
        };

        entry.Lines.Add(NewLine(cash, 500m, 0m, 1));
        entry.Lines.Add(NewLine(revenue, 0m, 500m, 2));

        foreach (var line in entry.Lines)
            line.JournalEntryId = entry.Id;

        return entry;
    }

    /// <summary>Runs the command straight away. The real runner is tested against the database, not here.</summary>
    public sealed class PassThroughIdempotency : IIdempotentCommandRunner
    {
        public int Calls { get; private set; }

        public async Task<IdempotentResult<T>> RunAsync<T>(
            IdempotencyRequest request,
            Func<CancellationToken, Task<GenericResult<T>>> command,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return new IdempotentResult<T>(await command(cancellationToken), false, request.SuccessStatusCode);
        }
    }

    public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
