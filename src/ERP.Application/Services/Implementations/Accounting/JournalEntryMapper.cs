using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Accounting;
using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>Turns journal entries into DTOs. Written by hand because the totals and the reversal links are calculated.</summary>
internal static class JournalEntryMapper
{
    public static JournalEntryDto ToDto(JournalEntry entry)
    {
        var lines = entry.Lines
            .OrderBy(line => line.LineNumber)
            .ThenBy(line => line.Id)
            .Select(line => new JournalLineDto
            {
                Id = line.Id,
                LineNumber = line.LineNumber,
                AccountId = line.AccountId,
                AccountCode = line.Account?.Code ?? string.Empty,
                Debit = line.Debit,
                Credit = line.Credit,
                Description = line.Description
            })
            .ToList();

        var totalDebit = JournalEntryCalculator.TotalDebit(entry.Lines);
        var totalCredit = JournalEntryCalculator.TotalCredit(entry.Lines);

        return new JournalEntryDto
        {
            Id = entry.Id,
            EntryNumber = entry.EntryNumber,
            EntryDate = entry.EntryDate,
            Reference = entry.Reference,
            Description = entry.Description,
            Status = entry.Status,
            SourceType = entry.SourceType,
            SourceId = entry.SourceId,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            IsBalanced = totalDebit == totalCredit,
            Difference = Math.Abs(totalDebit - totalCredit),
            ReversesEntryId = entry.ReversalOfJournalEntryId,
            ReversedByEntryId = entry.Reversals.Select(reversal => (Guid?)reversal.Id).FirstOrDefault(),
            Lines = lines,
            CreatedBy = entry.CreatedBy,
            PostedAt = entry.PostedAt,
            Version = Convert.ToBase64String(entry.RowVersion)
        };
    }

    public static JournalEntrySummaryDto ToSummaryDto(JournalEntrySummaryRow row) => new()
    {
        Id = row.Id,
        EntryNumber = row.EntryNumber,
        EntryDate = row.EntryDate,
        Reference = row.Reference,
        Description = row.Description,
        Status = row.Status,
        SourceType = row.SourceType,
        SourceId = row.SourceId,
        TotalDebit = row.TotalDebit,
        TotalCredit = row.TotalCredit,
        IsBalanced = row.TotalDebit == row.TotalCredit,
        LineCount = row.LineCount,
        CreatedBy = row.CreatedBy,
        PostedAt = row.PostedAt,
        Version = Convert.ToBase64String(row.RowVersion)
    };
}
