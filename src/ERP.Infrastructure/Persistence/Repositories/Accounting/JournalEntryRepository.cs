using System.Data;
using ERP.Application.Common.Models;
using ERP.Application.Repositories.Accounting;
using ERP.Domain.Entities.Accounting;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP.Infrastructure.Persistence.Repositories.Accounting;

public class JournalEntryRepository : GenericRepository<JournalEntry>, IJournalEntryRepository
{
    private readonly FinoraDbContext _context;

    public JournalEntryRepository(FinoraDbContext context) : base(context)
    {
        _context = context;
    }

    public Task<JournalEntry?> GetWithLinesAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.JournalEntries
            .AsNoTracking()
            .Include(entry => entry.Lines)
                .ThenInclude(line => line.Account)
            .Include(entry => entry.Reversals)
            .FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public Task<JournalEntry?> GetWithLinesForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.JournalEntries
            .Include(entry => entry.Lines)
                .ThenInclude(line => line.Account)
            .FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public async Task<PaginatedList<JournalEntrySummaryRow>> GetSummariesAsync(
        JournalEntryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _context.JournalEntries.AsNoTracking();

        if (filter.Status is { } status)
            query = query.Where(entry => entry.Status == status);
        if (filter.From is { } fromDate)
            query = query.Where(entry => entry.EntryDate >= fromDate);
        if (filter.To is { } toDate)
            query = query.Where(entry => entry.EntryDate <= toDate);
        if (filter.SourceType is { } sourceType)
            query = query.Where(entry => entry.SourceType == sourceType);
        if (filter.SourceId is { } sourceId)
            query = query.Where(entry => entry.SourceId == sourceId);
        if (filter.CreatedBy is { } createdBy)
            query = query.Where(entry => entry.CreatedBy == createdBy);
        if (filter.AccountId is { } accountId)
            query = query.Where(entry => entry.Lines.Any(line => line.AccountId == accountId));
        if (filter.Search is { } search)
        {
            query = query.Where(entry =>
                (entry.Reference != null && entry.Reference.Contains(search)) ||
                (entry.Description != null && entry.Description.Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var ordered = (filter.SortBy, filter.Descending) switch
        {
            ("entryNumber", false) => query.OrderBy(entry => entry.EntryNumber),
            ("entryNumber", true) => query.OrderByDescending(entry => entry.EntryNumber),
            ("createdAt", false) => query.OrderBy(entry => entry.CreatedAt).ThenBy(entry => entry.EntryNumber),
            ("createdAt", true) => query.OrderByDescending(entry => entry.CreatedAt).ThenByDescending(entry => entry.EntryNumber),
            ("status", false) => query.OrderBy(entry => entry.Status).ThenBy(entry => entry.EntryNumber),
            ("status", true) => query.OrderByDescending(entry => entry.Status).ThenByDescending(entry => entry.EntryNumber),
            (_, true) => query.OrderByDescending(entry => entry.EntryDate).ThenByDescending(entry => entry.EntryNumber),
            _ => query.OrderBy(entry => entry.EntryDate).ThenBy(entry => entry.EntryNumber)
        };

        var rows = await ordered
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(entry => new JournalEntrySummaryRow(
                entry.Id,
                entry.EntryNumber,
                entry.EntryDate,
                entry.Reference,
                entry.Description,
                entry.Status,
                entry.SourceType,
                entry.SourceId,
                entry.Lines.Sum(line => line.Debit),
                entry.Lines.Sum(line => line.Credit),
                entry.Lines.Count(),
                entry.CreatedBy,
                entry.PostedAt,
                entry.RowVersion))
            .ToListAsync(cancellationToken);

        return new PaginatedList<JournalEntrySummaryRow>(rows, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<IReadOnlyList<Account>> GetAccountsAsync(
        IReadOnlyCollection<Guid> accountIds,
        CancellationToken cancellationToken = default) =>
        await _context.Accounts
            .AsNoTracking()
            .Where(account => accountIds.Contains(account.Id))
            .ToListAsync(cancellationToken);

    public async Task<string> GetNextEntryNumberAsync(CancellationToken cancellationToken = default)
    {
        // SQL Server does not allow NEXT VALUE FOR inside a sub-query, and EF wraps SqlQueryRaw in one.
        // So the statement is sent directly, on the same connection and transaction as the rest of the request.
        var connection = _context.Database.GetDbConnection();
        var wasClosed = connection.State != ConnectionState.Open;
        if (wasClosed)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT NEXT VALUE FOR JournalEntryNumbers";
            command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();

            var value = await command.ExecuteScalarAsync(cancellationToken);
            return $"JE-{Convert.ToInt64(value):D6}";
        }
        finally
        {
            if (wasClosed)
                await connection.CloseAsync();
        }
    }

    public async Task<string?> GetSourceDisplayReferenceAsync(
        string sourceType,
        Guid sourceId,
        CancellationToken cancellationToken = default)
    {
        return sourceType switch
        {
            "Invoice" => await _context.Invoices
                .IgnoreQueryFilters()
                .Where(invoice => invoice.Id == sourceId)
                .Select(invoice => invoice.InvoiceNumber)
                .FirstOrDefaultAsync(cancellationToken),

            "Payment" => await _context.Payments
                .IgnoreQueryFilters()
                .Where(payment => payment.Id == sourceId)
                .Select(payment => payment.PaymentReference)
                .FirstOrDefaultAsync(cancellationToken),

            "Expense" => await _context.Expenses
                .IgnoreQueryFilters()
                .Where(expense => expense.Id == sourceId)
                .Select(expense => expense.ReferenceNumber)
                .FirstOrDefaultAsync(cancellationToken),

            _ => null
        };
    }

    public void AddLine(JournalEntryLine line) => _context.JournalEntryLines.Add(line);

    public void RemoveLine(JournalEntryLine line) => _context.JournalEntryLines.Remove(line);

    public void RemoveWithLines(JournalEntry entry)
    {
        _context.JournalEntryLines.RemoveRange(entry.Lines);
        _context.JournalEntries.Remove(entry);
    }
}
