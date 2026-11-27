using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Accounting;
using ERP.Domain.Entities.Accounting;

namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>The accounting rules every journal entry endpoint shares: amounts, totals, balance and what blocks posting.</summary>
internal static class JournalEntryCalculator
{
    public const int MinimumLines = 2;

    /// <summary>The largest amount the database column (19,4) can hold.</summary>
    public const decimal MaxAmount = 999_999_999_999_999m;

    /// <summary>
    /// A line needs exactly one side above zero. Amounts are positive, have at most 4 decimals and fit the column
    /// (SRS-JE-001, SRS-JE-004).
    /// </summary>
    public static bool IsValidAmounts(decimal debit, decimal credit)
    {
        if (debit < 0 || credit < 0)
            return false;

        if ((debit > 0) == (credit > 0))
            return false;

        var amount = debit > 0 ? debit : credit;
        return amount <= MaxAmount && Math.Round(amount, 4) == amount;
    }

    public static decimal TotalDebit(IEnumerable<JournalEntryLine> lines) => lines.Sum(line => line.Debit);

    public static decimal TotalCredit(IEnumerable<JournalEntryLine> lines) => lines.Sum(line => line.Credit);

    /// <summary>Everything that stops a Draft entry from being posted. Empty means it can be posted.</summary>
    public static List<JournalValidationIssueDto> FindPostingIssues(JournalEntry entry)
    {
        var issues = new List<JournalValidationIssueDto>();

        if (entry.Status != JournalEntryStatuses.Draft)
        {
            issues.Add(new JournalValidationIssueDto
            {
                Code = JournalEntryErrors.NotDraft,
                Message = $"Only Draft entries can be posted. This entry is {entry.Status}."
            });
        }

        var lines = entry.Lines.OrderBy(line => line.LineNumber).ThenBy(line => line.Id).ToList();

        if (lines.Count < MinimumLines)
        {
            issues.Add(new JournalValidationIssueDto
            {
                Code = JournalEntryErrors.TooFewLines,
                Message = $"An entry needs at least {MinimumLines} lines. This entry has {lines.Count}."
            });
        }

        foreach (var line in lines)
        {
            if (!IsValidAmounts(line.Debit, line.Credit))
            {
                issues.Add(new JournalValidationIssueDto
                {
                    Code = JournalEntryErrors.InvalidLine,
                    Message = "A line needs exactly one of debit and credit above zero.",
                    LineNumber = line.LineNumber
                });
            }

            if (line.Account is { IsActive: false })
            {
                issues.Add(new JournalValidationIssueDto
                {
                    Code = JournalEntryErrors.AccountInactive,
                    Message = $"Account {line.Account.Code} is inactive.",
                    LineNumber = line.LineNumber
                });
            }
        }

        var totalDebit = TotalDebit(lines);
        var totalCredit = TotalCredit(lines);
        if (totalDebit != totalCredit)
        {
            issues.Add(new JournalValidationIssueDto
            {
                Code = JournalEntryErrors.Unbalanced,
                Message = $"Total debit {totalDebit:0.####} and total credit {totalCredit:0.####} differ by " +
                          $"{Math.Abs(totalDebit - totalCredit):0.####}."
            });
        }

        return issues;
    }
}
