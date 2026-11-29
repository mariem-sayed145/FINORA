using AutoMapper;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.Billing;
using ERP.Application.Mapping.Billing;
using ERP.Application.Repositories.Billing;
using ERP.Application.Services.Implementations.Billing;
using ERP.Domain.Entities.Billing;
using ERP.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace ERP.InvoiceTests;

/// <summary>
/// Unit tests for the cancellation (E126) and credit (E127) operations
/// (SRS-FR-041, BRP-07).
/// </summary>
public sealed class InvoiceCancelCreditTests
{
    private readonly Mock<IInvoiceRepository> _repository = new(MockBehavior.Loose);
    private readonly Mock<ICreditNoteRepository> _creditNotes = new(MockBehavior.Loose);
    private readonly IMapper _mapper;

    public InvoiceCancelCreditTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<InvoiceMappingProfile>(),
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private InvoiceServices CreateSut() =>
        new(_repository.Object, _creditNotes.Object, _mapper);

    // ---------- E126 cancel ----------

    [Fact]
    public async Task CancelAsync_ShouldRequireReason()
    {
        var result = await CreateSut().CancelAsync(Guid.NewGuid(), new CancelInvoiceDto
        {
            Reason = "   ",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.ReasonRequired);
    }

    [Fact]
    public async Task CancelAsync_ShouldRejectDraftInvoice()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);

        var result = await CreateSut().CancelAsync(invoice.Id, new CancelInvoiceDto
        {
            Reason = "Wrong client",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.NotIssued);
    }

    [Fact]
    public async Task CancelAsync_ShouldRejectInvoiceWithPayments()
    {
        var invoice = BuildInvoice(InvoiceStatus.PartiallyPaid);
        invoice.Payments.Add(new Payment { Amount = 100m, Status = PaymentStatus.Completed });
        SetupForUpdate(invoice);

        var result = await CreateSut().CancelAsync(invoice.Id, new CancelInvoiceDto
        {
            Reason = "Client cancelled",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.HasPayments);
        invoice.Status.Should().Be(InvoiceStatus.PartiallyPaid);
    }

    [Fact]
    public async Task CancelAsync_ShouldCancelIssuedInvoiceWithoutPayments()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Invoice>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().CancelAsync(invoice.Id, new CancelInvoiceDto
        {
            Reason = "Issued in error",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Cancelled);
        invoice.Notes.Should().Contain("Issued in error");
    }

    [Fact]
    public async Task CancelAsync_ShouldRejectStaleVersion()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);

        var result = await CreateSut().CancelAsync(invoice.Id, new CancelInvoiceDto
        {
            Reason = "x",
            Version = Convert.ToBase64String([9, 9, 9])
        });

        result.Error.Should().Be(InvoiceErrors.VersionConflict);
    }

    // ---------- E127 credit ----------

    [Fact]
    public async Task CreditAsync_ShouldCreateCompensatingRecord()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Invoice>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        _creditNotes
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<CreditNote, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CreditNote?)null);

        var result = await CreateSut().CreditAsync(invoice.Id, new CreditInvoiceDto
        {
            Reason = "Service not delivered",
            Amount = 250m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Amount.Should().Be(250m);
        result.Data.Reference.Should().StartWith("CN-");
        invoice.CreditNotes.Should().ContainSingle();

        // The issued invoice itself is untouched.
        invoice.TotalAmount.Should().Be(1000m);
        invoice.Status.Should().Be(InvoiceStatus.Issued);
    }

    [Fact]
    public async Task CreditAsync_ShouldRejectAmountAboveRemainingBalance()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);

        var result = await CreateSut().CreditAsync(invoice.Id, new CreditInvoiceDto
        {
            Reason = "Too much",
            Amount = 1500m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.CreditExceedsRemainingBalance);
    }

    [Fact]
    public async Task CreditAsync_ShouldAccountForExistingPayments()
    {
        var invoice = BuildInvoice(InvoiceStatus.PartiallyPaid);
        invoice.Payments.Add(new Payment { Amount = 800m, Status = PaymentStatus.Completed });
        SetupForUpdate(invoice);

        // Remaining is 200, so 300 must be rejected.
        var result = await CreateSut().CreditAsync(invoice.Id, new CreditInvoiceDto
        {
            Reason = "Partial",
            Amount = 300m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.CreditExceedsRemainingBalance);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft)]
    [InlineData(InvoiceStatus.Cancelled)]
    public async Task CreditAsync_ShouldRejectNonCreditableStates(InvoiceStatus status)
    {
        var invoice = BuildInvoice(status);
        SetupForUpdate(invoice);

        var result = await CreateSut().CreditAsync(invoice.Id, new CreditInvoiceDto
        {
            Reason = "x",
            Amount = 10m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.NotCreditable);
    }

    [Fact]
    public async Task CreditAsync_ShouldRequirePositiveAmount()
    {
        var result = await CreateSut().CreditAsync(Guid.NewGuid(), new CreditInvoiceDto
        {
            Reason = "x",
            Amount = 0m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.InvalidAmount);
    }

    // ---------- helpers ----------

    private void SetupForUpdate(Invoice invoice)
    {
        _repository
            .Setup(r => r.GetWithDetailsForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);
    }

    private static Invoice BuildInvoice(InvoiceStatus status)
    {
        return new Invoice
        {
            Id = Guid.NewGuid(),
        InvoiceNumber = "INV-TEST-001",
        Status = status,
        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
        ClientId = Guid.NewGuid(),
        Subtotal = 1000m,
        TaxAmount = 0m,
        DiscountAmount = 0m,
        TotalAmount = 1000m,
        CreatedAt = DateTime.UtcNow,
            RowVersion = [1, 2, 3]
        };
    }
}
