using ERP.Application.Common;
using ERP.Application.Common.Errors;
using ERP.Application.Common.Models;
using ERP.Application.Common.Results;
using ERP.Application.DTOs.Accounting;
using ERP.Application.Repositories.Billing;
using ERP.Application.Services.Implementations.Billing;
using ERP.Application.Services.Interfaces.Accounting;
using ERP.Domain.Entities.Billing;
using FluentAssertions;
using Moq;

namespace ERP.InvoiceTests;

/// <summary>
/// Unit tests for <see cref="InvoiceJournalTraceService"/> (endpoint E129,
/// SRS-FR-059, BRU-06).
/// </summary>
public sealed class InvoiceJournalTraceServiceTests
{
    private readonly Mock<IInvoiceRepository> _invoices = new(MockBehavior.Loose);
    private readonly Mock<IJournalEntryServices> _journalEntries = new(MockBehavior.Loose);

    private InvoiceJournalTraceService CreateSut() =>
        new(_invoices.Object, _journalEntries.Object);

    [Fact]
    public async Task GetForInvoiceAsync_ShouldReturnNotFoundWhenInvoiceMissing()
    {
        _invoices
            .Setup(r => r.GetWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invoice?)null);

        var result = await CreateSut().GetForInvoiceAsync(Guid.NewGuid());

        result.Error.Should().Be(InvoiceErrors.NotFound);
    }

    [Fact]
    public async Task GetForInvoiceAsync_ShouldQueryInvoiceAndEachPaymentSource()
    {
        var invoice = BuildInvoice();
        var paymentId = Guid.NewGuid();
        invoice.Payments.Add(new Payment { Id = paymentId });

        _invoices
            .Setup(r => r.GetWithDetailsAsync(invoice.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);

        _journalEntries
            .Setup(r => r.GetAllAsync(
                It.IsAny<GetJournalEntriesQueryDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetJournalEntriesQueryDto query, CancellationToken _) =>
                GenericResult<PaginatedList<JournalEntrySummaryDto>>.Success(
                    new PaginatedList<JournalEntrySummaryDto>(
                        new List<JournalEntrySummaryDto>
                        {
                            new() { Id = Guid.NewGuid(), SourceType = query.SourceType ?? "", SourceId = query.SourceId }
                        },
                        1, 1, 100)));

        var result = await CreateSut().GetForInvoiceAsync(invoice.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Should().HaveCount(2); // one for the invoice + one for its payment

        _journalEntries.Verify(r => r.GetAllAsync(
            It.Is<GetJournalEntriesQueryDto>(q =>
                q.SourceType == JournalSourceTypes.Invoice && q.SourceId == invoice.Id),
            It.IsAny<CancellationToken>()), Times.Once);

        _journalEntries.Verify(r => r.GetAllAsync(
            It.Is<GetJournalEntriesQueryDto>(q =>
                q.SourceType == JournalSourceTypes.Payment && q.SourceId == paymentId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenDependenciesAreNull()
    {
        var actInvoices = () => new InvoiceJournalTraceService(null!, _journalEntries.Object);
        var actJournal = () => new InvoiceJournalTraceService(_invoices.Object, null!);

        actInvoices.Should().Throw<ArgumentNullException>();
        actJournal.Should().Throw<ArgumentNullException>();
    }

    private static Invoice BuildInvoice() => new()
    {
        Id = Guid.NewGuid(),
        InvoiceNumber = "INV-TEST-001",
        ClientId = Guid.NewGuid(),
        TotalAmount = 1000m,
        CreatedAt = DateTime.UtcNow
    };
}
