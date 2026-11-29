using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Billing;

namespace ERP.Application.Services.Interfaces.Billing;

/// <summary>
/// Use cases for creating and managing invoices
/// (SRS-FR-037..041, SRS-INV-001..013).
/// </summary>
public interface IInvoiceServices
{
    /// <summary>Returns a filtered, sorted and paginated page of invoices (E116).</summary>
    Task<PaginatedList<InvoiceDto>> GetAllAsync(
        GetInvoicesQueryDto query,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a draft invoice and computes its totals (E117).</summary>
    Task<GenericResult<InvoiceDto>> CreateAsync(
        CreateInvoiceDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Returns one invoice including its lines (E118).</summary>
    Task<GenericResult<InvoiceDto>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Updates the header of a draft invoice (E119).</summary>
    Task<GenericResult<InvoiceDto>> UpdateAsync(
        Guid id,
        UpdateInvoiceDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Previews the totals of a set of lines without persisting them (E120).</summary>
    GenericResult<InvoiceTotalsDto> CalculateTotals(CalculateInvoiceTotalsDto dto);

    /// <summary>Lists the lines of an invoice (E121).</summary>
    Task<GenericResult<IReadOnlyList<InvoiceLineDto>>> GetLinesAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Adds a line to a draft invoice and recomputes totals (E122).</summary>
    Task<GenericResult<InvoiceDto>> AddLineAsync(
        Guid id,
        CreateInvoiceLineDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a line of a draft invoice and recomputes totals (E123).</summary>
    Task<GenericResult<InvoiceDto>> UpdateLineAsync(
        Guid id,
        Guid lineId,
        UpdateInvoiceLineDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a line from a draft invoice and recomputes totals (E124).</summary>
    Task<GenericResult<InvoiceDto>> RemoveLineAsync(
        Guid id,
        Guid lineId,
        string version,
        CancellationToken cancellationToken = default);

    /// <summary>Issues a draft invoice, locking it against further edits (E125).</summary>
    Task<GenericResult<InvoiceDto>> IssueAsync(
        Guid id,
        IssueInvoiceDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Returns status and remaining balance of an invoice (E128).</summary>
    Task<GenericResult<InvoiceBalanceDto>> GetBalanceAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Cancels an issued invoice that has no recorded payments (E126).</summary>
    Task<GenericResult<InvoiceDto>> CancelAsync(
        Guid id,
        CancelInvoiceDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Issues a credit against an issued invoice as a separate record (E127).</summary>
    Task<GenericResult<CreditNoteDto>> CreditAsync(
        Guid id,
        CreditInvoiceDto dto,
        CancellationToken cancellationToken = default);
}
