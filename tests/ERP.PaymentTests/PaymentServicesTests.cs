using System.Linq.Expressions;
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

namespace ERP.PaymentTests;

/// <summary>
/// Unit tests for <see cref="PaymentServices"/> covering endpoints
/// E130–E134 (SRS-FR-042..045, SRS-PAY-001..009, BRP-06).
/// </summary>
public sealed class PaymentServicesTests
{
    private readonly Mock<IPaymentRepository> _payments = new(MockBehavior.Loose);
    private readonly Mock<IInvoiceRepository> _invoices = new(MockBehavior.Loose);
    private readonly IMapper _mapper;

    public PaymentServicesTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<PaymentMappingProfile>(),
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private PaymentServices CreateSut() =>
        new(_payments.Object, _invoices.Object, _mapper);

    // ---------- E130 record ----------

    [Fact]
    public async Task RecordAsync_ShouldMarkInvoicePartiallyPaidOnPartialPayment()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued, total: 1000m);
        SetupInvoiceForUpdate(invoice);
        _payments.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().RecordAsync(invoice.Id, new CreatePaymentDto
        {
            Amount = 400m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "BankTransfer",
            Reference = "TRX-001"
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Invoice.TotalPaid.Should().Be(400m);
        result.Data.Invoice.RemainingBalance.Should().Be(600m);
        result.Data.Invoice.Status.Should().Be(nameof(InvoiceStatus.PartiallyPaid));
        invoice.Payments.Should().ContainSingle();
    }

    [Fact]
    public async Task RecordAsync_ShouldMarkInvoicePaidWhenFullySettled()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued, total: 1000m);
        SetupInvoiceForUpdate(invoice);
        _payments.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().RecordAsync(invoice.Id, new CreatePaymentDto
        {
            Amount = 1000m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "Cash"
        });

        result.IsSuccess.Should().BeTrue();
        result.Data!.Invoice.Status.Should().Be(nameof(InvoiceStatus.Paid));
        result.Data.Invoice.RemainingBalance.Should().Be(0m);
    }

    [Fact]
    public async Task RecordAsync_ShouldRejectOverpayment()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued, total: 500m);
        SetupInvoiceForUpdate(invoice);

        var result = await CreateSut().RecordAsync(invoice.Id, new CreatePaymentDto
        {
            Amount = 600m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "Cash"
        });

        result.Error.Should().Be(PaymentErrors.ExceedsRemainingBalance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public async Task RecordAsync_ShouldRejectNonPositiveAmount(int amount)
    {
        var result = await CreateSut().RecordAsync(Guid.NewGuid(), new CreatePaymentDto
        {
            Amount = amount,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "Cash"
        });

        result.Error.Should().Be(PaymentErrors.InvalidAmount);
    }

    [Fact]
    public async Task RecordAsync_ShouldRejectFuturePaymentDate()
    {
        var result = await CreateSut().RecordAsync(Guid.NewGuid(), new CreatePaymentDto
        {
            Amount = 10m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            Method = "Cash"
        });

        result.Error.Should().Be(PaymentErrors.FutureDate);
    }

    [Fact]
    public async Task RecordAsync_ShouldRejectDraftInvoice()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft, total: 1000m);
        SetupInvoiceForUpdate(invoice);

        var result = await CreateSut().RecordAsync(invoice.Id, new CreatePaymentDto
        {
            Amount = 100m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "Cash"
        });

        result.Error.Should().Be(PaymentErrors.InvoiceNotPayable);
    }

    [Fact]
    public async Task RecordAsync_ShouldRejectUnknownInvoice()
    {
        _invoices
            .Setup(r => r.GetWithDetailsForUpdateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invoice?)null);

        var result = await CreateSut().RecordAsync(Guid.NewGuid(), new CreatePaymentDto
        {
            Amount = 100m,
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Method = "Cash"
        });

        result.Error.Should().Be(PaymentErrors.InvoiceNotFound);
    }

    // ---------- E134 reverse ----------

    [Fact]
    public async Task ReverseAsync_ShouldCreateCompensatingRecordAndRestoreBalance()
    {
        var invoice = BuildInvoice(InvoiceStatus.PartiallyPaid, total: 1000m);
        var original = new Payment
        {
            InvoiceId = invoice.Id,
            Amount = 400m,
            Status = PaymentStatus.Completed,
            Method = "Cash",
            RowVersion = [1, 2, 3],
            CreatedAt = DateTime.UtcNow
        };
        invoice.Payments.Add(original);
        original.Invoice = invoice;

        _payments
            .Setup(r => r.GetWithInvoiceForUpdateAsync(original.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(original);
        _payments.Setup(r => r.SetOriginalRowVersion(It.IsAny<Payment>(), It.IsAny<byte[]>()));
        _payments.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().ReverseAsync(original.Id, new ReversePaymentDto
        {
            Reason = "Recorded against the wrong invoice",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        original.Status.Should().Be(PaymentStatus.Reversed);
        result.Data!.Payment.ReversalOfPaymentId.Should().Be(original.Id);
        result.Data.Invoice.TotalPaid.Should().Be(0m);
        result.Data.Invoice.RemainingBalance.Should().Be(1000m);
    }

    [Fact]
    public async Task ReverseAsync_ShouldRequireReason()
    {
        var result = await CreateSut().ReverseAsync(Guid.NewGuid(), new ReversePaymentDto
        {
            Reason = "   ",
            Version = "AAAAAAA="
        });

        result.Error.Should().Be(PaymentErrors.ReasonRequired);
    }

    [Fact]
    public async Task ReverseAsync_ShouldRejectAlreadyReversedPayment()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued, total: 1000m);
        var original = new Payment
        {
            InvoiceId = invoice.Id,
            Amount = 100m,
            Status = PaymentStatus.Reversed,
            RowVersion = [1, 2, 3]
        };
        original.Invoice = invoice;

        _payments
            .Setup(r => r.GetWithInvoiceForUpdateAsync(original.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(original);

        var result = await CreateSut().ReverseAsync(original.Id, new ReversePaymentDto
        {
            Reason = "Again",
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(PaymentErrors.AlreadyReversed);
    }

    [Fact]
    public async Task ReverseAsync_ShouldRejectStaleVersion()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued, total: 1000m);
        var original = new Payment
        {
            InvoiceId = invoice.Id,
            Amount = 100m,
            Status = PaymentStatus.Completed,
            RowVersion = [1, 2, 3]
        };
        original.Invoice = invoice;

        _payments
            .Setup(r => r.GetWithInvoiceForUpdateAsync(original.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(original);

        var result = await CreateSut().ReverseAsync(original.Id, new ReversePaymentDto
        {
            Reason = "Mistake",
            Version = Convert.ToBase64String([9, 9, 9])
        });

        result.Error.Should().Be(PaymentErrors.VersionConflict);
    }

    // ---------- E133 get ----------

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFoundWhenMissing()
    {
        _payments
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Payment?)null);

        var result = await CreateSut().GetByIdAsync(Guid.NewGuid());

        result.Error.Should().Be(PaymentErrors.NotFound);
    }

    // ---------- constructor guard ----------

    [Fact]
    public void Constructor_ShouldThrowWhenDependenciesAreNull()
    {
        var actRepo = () => new PaymentServices(null!, _invoices.Object, _mapper);
        var actInv = () => new PaymentServices(_payments.Object, null!, _mapper);
        var actMap = () => new PaymentServices(_payments.Object, _invoices.Object, null!);

        actRepo.Should().Throw<ArgumentNullException>();
        actInv.Should().Throw<ArgumentNullException>();
        actMap.Should().Throw<ArgumentNullException>();
    }

    // ---------- helpers ----------

    private void SetupInvoiceForUpdate(Invoice invoice)
    {
        _invoices
            .Setup(r => r.GetWithDetailsForUpdateAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);
    }

    private static Invoice BuildInvoice(InvoiceStatus status, decimal total) => new()
    {
        Id = Guid.NewGuid(),
        InvoiceNumber = "INV-TEST-001",
        Status = status,
        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
        ClientId = Guid.NewGuid(),
        Subtotal = total,
        TaxAmount = 0m,
        DiscountAmount = 0m,
        TotalAmount = total,
        CreatedAt = DateTime.UtcNow,
        RowVersion = [4, 5, 6]
    };
}
