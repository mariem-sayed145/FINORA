using System.Linq.Expressions;
using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Exceptions;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Billing;
using ERP.Application.Repositories.Billing;
using ERP.Application.Services.Interfaces.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP.Application.Services.Implementations.Billing;

/// <summary>
/// Default implementation of <see cref="IInvoiceServices"/>.
/// </summary>
/// <remarks>
/// All monetary values are computed here and never taken from the client
/// (SRS-INV-003, SRS-INT-002):
/// <list type="bullet">
/// <item>line amount = quantity × unit price (SRS-INV-002)</item>
/// <item>subtotal = Σ line amounts</item>
/// <item>total = subtotal + tax − discount (BRU-02)</item>
/// <item>remaining balance = total − Σ valid payments (BRU-03)</item>
/// </list>
/// Journal entries are intentionally not created when an invoice is issued:
/// the accounting policy for revenue recognition is still open (OQ-11 / DR-04).
/// </remarks>
public sealed class InvoiceServices : IInvoiceServices
{
    private const string InvoiceNumberPrefix = "INV";

    private readonly IInvoiceRepository _repository;
    private readonly ICreditNoteRepository _creditNotes;
    private readonly IMapper _mapper;

    public InvoiceServices(
        IInvoiceRepository repository,
        ICreditNoteRepository creditNotes,
        IMapper mapper)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _creditNotes = creditNotes ?? throw new ArgumentNullException(nameof(creditNotes));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    /// <inheritdoc />
    public async Task<PaginatedList<InvoiceDto>> GetAllAsync(
        GetInvoicesQueryDto query,
        CancellationToken cancellationToken = default)
    {
        // Lines and payments are loaded by the repository so that the derived
        // amounts (total paid, remaining balance) are correct in list responses.
        var invoices = await _repository.GetPagedWithDetailsAsync(
            query.PageNumber,
            query.PageSize,
            BuildPredicate(query),
            items => ApplySorting(items, query.SortBy, query.Descending),
            cancellationToken);

        return new PaginatedList<InvoiceDto>(
            _mapper.Map<IReadOnlyList<InvoiceDto>>(invoices.Items),
            invoices.TotalCount,
            invoices.PageNumber,
            invoices.PageSize);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> CreateAsync(
        CreateInvoiceDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.Lines.Count == 0)
            return Failure(InvoiceErrors.NoLines);

        var lines = dto.Lines
            .Select(line => _mapper.Map<InvoiceLine>(line))
            .ToList();

        foreach (var line in lines)
        {
            if (line.Quantity <= 0 || line.UnitPrice < 0)
                return Failure(InvoiceErrors.InvalidAmount);

            line.LineTotal = CalculateLineTotal(line.Quantity, line.UnitPrice);
        }

        var subtotal = lines.Sum(line => line.LineTotal);

        if (dto.DiscountAmount > subtotal + dto.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dto.DueDate < today)
            return Failure(InvoiceErrors.DueDateBeforeIssueDate);

        var invoice = new Invoice
        {
            InvoiceNumber = await GenerateInvoiceNumberAsync(cancellationToken),
            Status = InvoiceStatus.Draft,
            IssueDate = today,
            DueDate = dto.DueDate,
            ClientId = dto.ClientId,
            ContractId = dto.ContractId,
            ContractedServiceId = dto.ContractedServiceId,
            AssignmentId = dto.AssignmentId,
            TaxAmount = dto.TaxAmount,
            DiscountAmount = dto.DiscountAmount,
            CurrencyCode = NormalizeOptionalText(dto.CurrencyCode),
            Notes = NormalizeOptionalText(dto.Notes),
            CreatedAt = DateTime.UtcNow,
            Lines = lines
        };

        ApplyTotals(invoice);

        await _repository.AddAsync(invoice, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsAsync(id, cancellationToken);

        return invoice is null
            ? Failure(InvoiceErrors.NotFound)
            : Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> UpdateAsync(
        Guid id,
        UpdateInvoiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return Failure(InvoiceErrors.VersionConflict);

        if (invoice.Status != InvoiceStatus.Draft)
            return Failure(InvoiceErrors.NotDraft);

        if (dto.DiscountAmount > invoice.Subtotal + dto.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        var issueDate = invoice.IssueDate;
        if (dto.DueDate < issueDate)
            return Failure(InvoiceErrors.DueDateBeforeIssueDate);

        invoice.DueDate = dto.DueDate;
        invoice.TaxAmount = dto.TaxAmount;
        invoice.DiscountAmount = dto.DiscountAmount;
        invoice.ContractId = dto.ContractId;
        invoice.ContractedServiceId = dto.ContractedServiceId;
        invoice.AssignmentId = dto.AssignmentId;
        invoice.CurrencyCode = NormalizeOptionalText(dto.CurrencyCode);
        invoice.Notes = NormalizeOptionalText(dto.Notes);

        ApplyTotals(invoice);
        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(InvoiceErrors.VersionConflict);
        }

        return Success(invoice);
    }

    /// <inheritdoc />
    public GenericResult<InvoiceTotalsDto> CalculateTotals(CalculateInvoiceTotalsDto dto)
    {
        if (dto.Lines.Count == 0)
            return GenericResult<InvoiceTotalsDto>.Failure(InvoiceErrors.NoLines);

        var lineAmounts = new List<decimal>(dto.Lines.Count);

        foreach (var line in dto.Lines)
        {
            if (line.Quantity <= 0 || line.UnitPrice < 0)
                return GenericResult<InvoiceTotalsDto>.Failure(InvoiceErrors.InvalidAmount);

            lineAmounts.Add(CalculateLineTotal(line.Quantity, line.UnitPrice));
        }

        var subtotal = lineAmounts.Sum();

        if (dto.DiscountAmount > subtotal + dto.TaxAmount)
            return GenericResult<InvoiceTotalsDto>.Failure(
                InvoiceErrors.DiscountExceedsSubtotal);

        return GenericResult<InvoiceTotalsDto>.Success(new InvoiceTotalsDto
        {
            Subtotal = subtotal,
            TaxAmount = dto.TaxAmount,
            DiscountAmount = dto.DiscountAmount,
            Total = subtotal + dto.TaxAmount - dto.DiscountAmount,
            LineAmounts = lineAmounts
        });
    }

    /// <inheritdoc />
    public async Task<GenericResult<IReadOnlyList<InvoiceLineDto>>> GetLinesAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsAsync(id, cancellationToken);

        if (invoice is null)
            return GenericResult<IReadOnlyList<InvoiceLineDto>>.Failure(
                InvoiceErrors.NotFound);

        var lines = invoice.Lines
            .OrderBy(line => line.Id)
            .Select(_mapper.Map<InvoiceLineDto>)
            .ToList();

        return GenericResult<IReadOnlyList<InvoiceLineDto>>.Success(lines);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> AddLineAsync(
        Guid id,
        CreateInvoiceLineDto dto,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (invoice.Status != InvoiceStatus.Draft)
            return Failure(InvoiceErrors.NotDraft);

        if (dto.Quantity <= 0 || dto.UnitPrice < 0)
            return Failure(InvoiceErrors.InvalidAmount);

        var line = _mapper.Map<InvoiceLine>(dto);
        line.InvoiceId = invoice.Id;
        line.LineTotal = CalculateLineTotal(line.Quantity, line.UnitPrice);

        var newSubtotal = invoice.Lines.Sum(l => l.LineTotal) + line.LineTotal;

        if (invoice.DiscountAmount > newSubtotal + invoice.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        invoice.Lines.Add(line);
        ApplyTotals(invoice);

        await _repository.SaveChangesAsync(cancellationToken);

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> UpdateLineAsync(
        Guid id,
        Guid lineId,
        UpdateInvoiceLineDto dto,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return Failure(InvoiceErrors.VersionConflict);

        if (invoice.Status != InvoiceStatus.Draft)
            return Failure(InvoiceErrors.NotDraft);

        var line = invoice.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line is null)
            return Failure(InvoiceErrors.LineNotFound);

        if (dto.Quantity <= 0 || dto.UnitPrice < 0)
            return Failure(InvoiceErrors.InvalidAmount);

        line.Description = dto.Description.Trim();
        line.Quantity = dto.Quantity;
        line.UnitPrice = dto.UnitPrice;
        line.LineTotal = CalculateLineTotal(dto.Quantity, dto.UnitPrice);
        line.ContractServiceId = dto.ServiceId;

        var newSubtotal = invoice.Lines.Sum(l => l.LineTotal);

        if (invoice.DiscountAmount > newSubtotal + invoice.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        ApplyTotals(invoice);
        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(InvoiceErrors.VersionConflict);
        }

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> RemoveLineAsync(
        Guid id,
        Guid lineId,
        string version,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(version, out var requestedVersion))
            return Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return Failure(InvoiceErrors.VersionConflict);

        if (invoice.Status != InvoiceStatus.Draft)
            return Failure(InvoiceErrors.NotDraft);

        var line = invoice.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line is null)
            return Failure(InvoiceErrors.LineNotFound);

        if (invoice.Lines.Count <= 1)
            return Failure(InvoiceErrors.LastLineCannotBeRemoved);

        invoice.Lines.Remove(line);

        var newSubtotal = invoice.Lines.Sum(l => l.LineTotal);

        if (invoice.DiscountAmount > newSubtotal + invoice.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        ApplyTotals(invoice);
        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(InvoiceErrors.VersionConflict);
        }

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> IssueAsync(
        Guid id,
        IssueInvoiceDto dto,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return Failure(InvoiceErrors.VersionConflict);

        if (invoice.Status != InvoiceStatus.Draft)
            return Failure(InvoiceErrors.NotDraft);

        if (invoice.Lines.Count == 0)
            return Failure(InvoiceErrors.NoLines);

        if (dto.DueDate < dto.IssueDate)
            return Failure(InvoiceErrors.DueDateBeforeIssueDate);

        if (invoice.DiscountAmount > invoice.Subtotal + invoice.TaxAmount)
            return Failure(InvoiceErrors.DiscountExceedsSubtotal);

        invoice.Status = InvoiceStatus.Issued;
        invoice.IssueDate = dto.IssueDate;
        invoice.DueDate = dto.DueDate;

        // TODO(DR-04 / OQ-11): create and post the receivable/revenue journal entry
        // inside this transaction once the Finance stakeholder confirms the
        // revenue-recognition policy. Until then issuing only changes the status.

        ApplyTotals(invoice);
        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(InvoiceErrors.VersionConflict);
        }

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceBalanceDto>> GetBalanceAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _repository.GetWithDetailsAsync(id, cancellationToken);

        if (invoice is null)
            return GenericResult<InvoiceBalanceDto>.Failure(InvoiceErrors.NotFound);

        var paid = SumValidPayments(invoice);
        var remaining = invoice.TotalAmount - paid;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var daysOverdue = remaining > 0 && invoice.DueDate < today
            ? today.DayNumber - invoice.DueDate.DayNumber
            : 0;

        return GenericResult<InvoiceBalanceDto>.Success(new InvoiceBalanceDto
        {
            InvoiceId = invoice.Id,
            Total = invoice.TotalAmount,
            TotalPaid = paid,
            RemainingBalance = remaining,
            Status = invoice.Status.ToString(),
            DueDate = invoice.DueDate,
            DaysOverdue = daysOverdue,
            Version = Convert.ToBase64String(invoice.RowVersion)
        });
    }

    /// <inheritdoc />
    public async Task<GenericResult<InvoiceDto>> CancelAsync(
        Guid id,
        CancelInvoiceDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return Failure(InvoiceErrors.ReasonRequired);

        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return Failure(InvoiceErrors.VersionConflict);

        // SRS-FR-041 keeps this blocked until the reversal policy is decided;
        // payments must be reversed first. Checked before the status so an
        // invoice that already received money reports the more specific reason.
        if (SumValidPayments(invoice) > 0)
            return Failure(InvoiceErrors.HasPayments);

        if (invoice.Status != InvoiceStatus.Issued)
            return Failure(InvoiceErrors.NotIssued);

        invoice.Status = InvoiceStatus.Cancelled;
        invoice.Notes = AppendNote(invoice.Notes, $"Cancelled: {dto.Reason.Trim()}");

        // TODO(DR-04 / OQ-11): post the reversing journal entry once the
        // accounting policy for cancellations is confirmed.

        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure(InvoiceErrors.VersionConflict);
        }

        return Success(invoice);
    }

    /// <inheritdoc />
    public async Task<GenericResult<CreditNoteDto>> CreditAsync(
        Guid id,
        CreditInvoiceDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.ReasonRequired);

        if (dto.Amount <= 0)
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.InvalidAmount);

        var invoice = await _repository.GetWithDetailsForUpdateAsync(id, cancellationToken);
        if (invoice is null)
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.NotFound);

        if (!TryDecodeVersion(dto.Version, out var requestedVersion))
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.InvalidVersion);

        if (!invoice.RowVersion.SequenceEqual(requestedVersion))
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.VersionConflict);

        // Only issued and unsettled invoices can be credited.
        if (invoice.Status is not (InvoiceStatus.Issued
            or InvoiceStatus.PartiallyPaid
            or InvoiceStatus.Overdue))
        {
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.NotCreditable);
        }

        var remaining = invoice.TotalAmount - SumValidPayments(invoice);
        if (dto.Amount > remaining)
            return GenericResult<CreditNoteDto>.Failure(
                InvoiceErrors.CreditExceedsRemainingBalance);

        var creditDate = dto.CreditDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        // Compensating record: the invoice itself is never edited (BRP-07).
        var creditNote = new CreditNote
        {
            Reference = await GenerateCreditNoteReferenceAsync(cancellationToken),
            InvoiceId = invoice.Id,
            Amount = dto.Amount,
            Reason = dto.Reason.Trim(),
            CreditDate = creditDate,
            CurrencyCode = NormalizeOptionalText(dto.CurrencyCode),
            CreatedAt = DateTime.UtcNow
        };

        invoice.CreditNotes.Add(creditNote);
        _repository.SetOriginalRowVersion(invoice, requestedVersion);

        // TODO(DR-04 / OQ-11): post the credit journal entry here.

        try
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return GenericResult<CreditNoteDto>.Failure(InvoiceErrors.VersionConflict);
        }

        return GenericResult<CreditNoteDto>.Success(_mapper.Map<CreditNoteDto>(creditNote));
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>Computes a single line amount: quantity × unit price.</summary>
    private static decimal CalculateLineTotal(decimal quantity, decimal unitPrice) =>
        quantity * unitPrice;

    /// <summary>
    /// Recomputes and stores the derived invoice amounts. TotalPaid and the
    /// remaining balance stay derived at read time because they depend on
    /// payments recorded by the Payments module.
    /// </summary>
    private static void ApplyTotals(Invoice invoice)
    {
        invoice.Subtotal = invoice.Lines.Sum(line => line.LineTotal);
        invoice.TotalAmount =
            invoice.Subtotal + invoice.TaxAmount - invoice.DiscountAmount;
    }

    private static decimal SumValidPayments(Invoice invoice) =>
        invoice.Payments
            .Where(payment => payment.Status != PaymentStatus.Reversed)
            .Sum(payment => payment.Amount);

    private async Task<string> GenerateInvoiceNumberAsync(
        CancellationToken cancellationToken)
    {
        // Format: INV-YYYYMMDD-NNN. The unique index on InvoiceNumber guards
        // the remainder; collision risk is negligible for a single company.
        var prefix = $"{InvoiceNumberPrefix}-{DateTime.UtcNow:yyyyMMdd}";

        var existing = await _repository.FindAsync(
            invoice => invoice.InvoiceNumber.StartsWith(prefix),
            cancellationToken);

        return $"{prefix}-{(existing is null ? 1 : 2):D3}";
    }

    /// <summary>
    /// Generates a sequential credit note reference (CN-YYYYMMDD-NNN). The unique
    /// index on Reference guards the remainder.
    /// </summary>
    private async Task<string> GenerateCreditNoteReferenceAsync(
        CancellationToken cancellationToken)
    {
        var prefix = $"CN-{DateTime.UtcNow:yyyyMMdd}";

        var existing = await _creditNotes.FindAsync(
            note => note.Reference.StartsWith(prefix),
            cancellationToken);

        return $"{prefix}-{(existing is null ? 1 : 2):D3}";
    }

    /// <summary>Appends a line to an optional notes field without losing history.</summary>
    private static string AppendNote(string? existing, string addition) =>
        string.IsNullOrWhiteSpace(existing) ? addition : $"{existing}{Environment.NewLine}{addition}";

    private static bool TryDecodeVersion(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private GenericResult<InvoiceDto> Success(Invoice invoice) =>
        GenericResult<InvoiceDto>.Success(_mapper.Map<InvoiceDto>(invoice));

    private static GenericResult<InvoiceDto> Failure(string error) =>
        GenericResult<InvoiceDto>.Failure(error);

    private static Expression<Func<Invoice, bool>> BuildPredicate(
        GetInvoicesQueryDto query)
    {
        var status = string.IsNullOrWhiteSpace(query.Status)
            ? null
            : query.Status.Trim();

        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return invoice =>
            (status == null || invoice.Status.ToString() == status) &&
            (!query.ClientId.HasValue || invoice.ClientId == query.ClientId.Value) &&
            (!query.ContractId.HasValue || invoice.ContractId == query.ContractId.Value) &&
            (!query.AssignmentId.HasValue || invoice.AssignmentId == query.AssignmentId.Value) &&
            (!query.IssueFrom.HasValue || invoice.IssueDate >= query.IssueFrom.Value) &&
            (!query.IssueTo.HasValue || invoice.IssueDate <= query.IssueTo.Value) &&
            (!query.DueFrom.HasValue || invoice.DueDate >= query.DueFrom.Value) &&
            (!query.DueTo.HasValue || invoice.DueDate <= query.DueTo.Value) &&
            (!query.MinTotal.HasValue || invoice.TotalAmount >= query.MinTotal.Value) &&
            (!query.MaxTotal.HasValue || invoice.TotalAmount <= query.MaxTotal.Value) &&
            (!query.Overdue.HasValue ||
             (query.Overdue.Value
                 ? invoice.DueDate < today && invoice.Status != InvoiceStatus.Paid
                   && invoice.Status != InvoiceStatus.Cancelled
                 : invoice.DueDate >= today)) &&
            (search == null || invoice.InvoiceNumber.Contains(search));
    }

    private static IOrderedQueryable<Invoice> ApplySorting(
        IQueryable<Invoice> invoices,
        string? sortBy,
        bool descending)
    {
        // Secondary key on Id keeps paging deterministic when values collide.
        return (sortBy?.Trim().ToLowerInvariant(), descending) switch
        {
            ("invoicenumber", false) =>
                invoices.OrderBy(i => i.InvoiceNumber).ThenBy(i => i.Id),
            ("invoicenumber", true) =>
                invoices.OrderByDescending(i => i.InvoiceNumber).ThenByDescending(i => i.Id),

            ("issuedate", false) =>
                invoices.OrderBy(i => i.IssueDate).ThenBy(i => i.Id),
            ("issuedate", true) =>
                invoices.OrderByDescending(i => i.IssueDate).ThenByDescending(i => i.Id),

            ("duedate", false) =>
                invoices.OrderBy(i => i.DueDate).ThenBy(i => i.Id),
            ("duedate", true) =>
                invoices.OrderByDescending(i => i.DueDate).ThenByDescending(i => i.Id),

            ("total", false) =>
                invoices.OrderBy(i => i.TotalAmount).ThenBy(i => i.Id),
            ("total", true) =>
                invoices.OrderByDescending(i => i.TotalAmount).ThenByDescending(i => i.Id),

            ("createdat", false) =>
                invoices.OrderBy(i => i.CreatedAt).ThenBy(i => i.Id),

            _ =>
                invoices.OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id)
        };
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
