namespace ERP.Application.Repositories.Accounting;

public sealed record LedgerAccountRow(Guid Id, string Code, string Name, string Type);

/// <summary>One line of an account with its entry, in the order the ledger shows them.</summary>
public sealed record LedgerLineRow(
    Guid JournalEntryId,
    string EntryNumber,
    DateOnly EntryDate,
    int LineNumber,
    Guid LineId,
    decimal Debit,
    decimal Credit,
    string? Description,
    string SourceType,
    Guid? SourceId);

/// <summary>Debit and credit totals of one account.</summary>
public sealed record AccountBalanceRow(
    Guid AccountId,
    string Code,
    string Name,
    string Type,
    decimal Debit,
    decimal Credit);
