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

namespace ERP.InvoiceTests;

/// <summary>
/// Unit tests for <see cref="InvoiceServices"/> covering endpoints
/// E116–E125 and E128 (SRS-FR-037..041, SRS-INV-001..013, BRU-02/03).
/// </summary>
public sealed class InvoiceServicesTests
{
    private readonly Mock<IInvoiceRepository> _repository = new(MockBehavior.Loose);
    private readonly Mock<ICreditNoteRepository> _creditNotes = new(MockBehavior.Loose);
    private readonly IMapper _mapper;

    public InvoiceServicesTests()
    {
        var config = new MapperConfiguration(
            cfg => cfg.AddProfile<InvoiceMappingProfile>(),
            NullLoggerFactory.Instance);
        _mapper = config.CreateMapper();
    }

    private InvoiceServices CreateSut() =>
        new(_repository.Object, _creditNotes.Object, _mapper);

    // ---------- totals math (BRU-02) ----------

    [Fact]
    public void CalculateTotals_ShouldApplySubtotalPlusTaxMinusDiscount()
    {
        var dto = new CalculateInvoiceTotalsDto
        {
            TaxAmount = 750m,
            DiscountAmount = 250m,
            Lines =
            [
                new CalculateInvoiceLineDto { Quantity = 3m, UnitPrice = 2500m },
                new CalculateInvoiceLineDto { Quantity = 2m, UnitPrice = 100m }
            ]
        };

        var result = CreateSut().CalculateTotals(dto);

        result.IsSuccess.Should().BeTrue();
        result.Data!.LineAmounts.Should().Equal(7500m, 200m);
        result.Data.Subtotal.Should().Be(7700m);
        result.Data.Total.Should().Be(7700m + 750m - 250m);
    }

    [Fact]
    public void CalculateTotals_ShouldRejectDiscountAboveSubtotalPlusTax()
    {
        var dto = new CalculateInvoiceTotalsDto
        {
            TaxAmount = 0m,
            DiscountAmount = 500m,
            Lines = [new CalculateInvoiceLineDto { Quantity = 1m, UnitPrice = 100m }]
        };

        var result = CreateSut().CalculateTotals(dto);

        result.Error.Should().Be(InvoiceErrors.DiscountExceedsSubtotal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void CalculateTotals_ShouldRejectNonPositiveQuantity(int quantity)
    {
        var dto = new CalculateInvoiceTotalsDto
        {
            Lines = [new CalculateInvoiceLineDto { Quantity = quantity, UnitPrice = 10m }]
        };

        var result = CreateSut().CalculateTotals(dto);

        result.Error.Should().Be(InvoiceErrors.InvalidAmount);
    }

    [Fact]
    public void CalculateTotals_ShouldRejectEmptyLineSet()
    {
        var result = CreateSut().CalculateTotals(new CalculateInvoiceTotalsDto());

        result.Error.Should().Be(InvoiceErrors.NoLines);
    }

    // ---------- E117 create ----------

    [Fact]
    public async Task CreateAsync_ShouldComputeTotalsAndStartAsDraft()
    {
        SetupInvoiceNumberLookup();
        Invoice? added = null;

        _repository
            .Setup(r => r.AddAsync(It.IsAny<Invoice>(), It.IsAny<CancellationToken>()))
            .Callback<Invoice, CancellationToken>((i, _) => added = i)
            .Returns(Task.CompletedTask);
        _repository
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await CreateSut().CreateAsync(new CreateInvoiceDto
        {
            ClientId = Guid.NewGuid(),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
            TaxAmount = 100m,
            DiscountAmount = 50m,
            Lines =
            [
                new CreateInvoiceLineDto
                {
                    Description = "Bookkeeping",
                    Quantity = 2m,
                    UnitPrice = 500m
                }
            ]
        });

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.Status.Should().Be(InvoiceStatus.Draft);
        added.Subtotal.Should().Be(1000m);
        added.TotalAmount.Should().Be(1050m);
        added.InvoiceNumber.Should().StartWith("INV-");
        added.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectWhenNoLinesSupplied()
    {
        var result = await CreateSut().CreateAsync(new CreateInvoiceDto
        {
            ClientId = Guid.NewGuid(),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
        });

        result.Error.Should().Be(InvoiceErrors.NoLines);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectNegativeUnitPrice()
    {
        var result = await CreateSut().CreateAsync(new CreateInvoiceDto
        {
            ClientId = Guid.NewGuid(),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            Lines =
            [
                new CreateInvoiceLineDto
                {
                    Description = "Bad line",
                    Quantity = 1m,
                    UnitPrice = -5m
                }
            ]
        });

        result.Error.Should().Be(InvoiceErrors.InvalidAmount);
    }

    [Fact]
    public async Task CreateAsync_ShouldRejectPastDueDate()
    {
        var result = await CreateSut().CreateAsync(new CreateInvoiceDto
        {
            ClientId = Guid.NewGuid(),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            Lines =
            [
                new CreateInvoiceLineDto
                {
                    Description = "Line",
                    Quantity = 1m,
                    UnitPrice = 10m
                }
            ]
        });

        result.Error.Should().Be(InvoiceErrors.DueDateBeforeIssueDate);
    }

    // ---------- E119 update ----------

    [Fact]
    public async Task UpdateAsync_ShouldRejectIssuedInvoice()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);

        var result = await CreateSut().UpdateAsync(invoice.Id, new UpdateInvoiceDto
        {
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.NotDraft);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRecomputeTotalsOnDraft()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Invoice>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var due = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(20));

        var result = await CreateSut().UpdateAsync(invoice.Id, new UpdateInvoiceDto
        {
            DueDate = due,
            TaxAmount = 300m,
            DiscountAmount = 100m,
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        invoice.DueDate.Should().Be(due);
        invoice.TotalAmount.Should().Be(invoice.Subtotal + 300m - 100m);
    }

    [Fact]
    public async Task UpdateAsync_ShouldRejectStaleVersion()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);

        var result = await CreateSut().UpdateAsync(invoice.Id, new UpdateInvoiceDto
        {
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            Version = Convert.ToBase64String([9, 9, 9])
        });

        result.Error.Should().Be(InvoiceErrors.VersionConflict);
    }

    // ---------- E122 / E123 / E124 lines ----------

    [Fact]
    public async Task AddLineAsync_ShouldRecomputeSubtotalAndTotal()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateSut().AddLineAsync(invoice.Id, new CreateInvoiceLineDto
        {
            Description = "Extra work",
            Quantity = 4m,
            UnitPrice = 250m
        });

        result.IsSuccess.Should().BeTrue();
        invoice.Lines.Should().HaveCount(2);
        invoice.Lines.Sum(l => l.LineTotal).Should().Be(2000m);
        invoice.Subtotal.Should().Be(2000m);
        invoice.TotalAmount.Should().Be(2000m);
    }

    [Fact]
    public async Task UpdateLineAsync_ShouldRejectUnknownLine()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);

        var result = await CreateSut().UpdateLineAsync(
            invoice.Id,
            Guid.NewGuid(),
            new UpdateInvoiceLineDto
            {
                Description = "x",
                Quantity = 1m,
                UnitPrice = 1m,
                Version = Convert.ToBase64String([1, 2, 3])
            });

        result.Error.Should().Be(InvoiceErrors.LineNotFound);
    }

    [Fact]
    public async Task RemoveLineAsync_ShouldRefuseToRemoveLastLine()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);
        var onlyLine = invoice.Lines.First();

        var result = await CreateSut().RemoveLineAsync(
            invoice.Id,
            onlyLine.Id,
            Convert.ToBase64String([1, 2, 3]));

        result.Error.Should().Be(InvoiceErrors.LastLineCannotBeRemoved);
    }

    // ---------- E125 issue ----------

    [Fact]
    public async Task IssueAsync_ShouldMoveDraftToIssued()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);
        _repository.Setup(r => r.SetOriginalRowVersion(It.IsAny<Invoice>(), It.IsAny<byte[]>()));
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await CreateSut().IssueAsync(invoice.Id, new IssueInvoiceDto
        {
            IssueDate = today,
            DueDate = today.AddDays(30),
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.IsSuccess.Should().BeTrue();
        invoice.Status.Should().Be(InvoiceStatus.Issued);
        invoice.IssueDate.Should().Be(today);
    }

    [Fact]
    public async Task IssueAsync_ShouldRejectDueDateBeforeIssueDate()
    {
        var invoice = BuildInvoice(InvoiceStatus.Draft);
        SetupForUpdate(invoice);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await CreateSut().IssueAsync(invoice.Id, new IssueInvoiceDto
        {
            IssueDate = today,
            DueDate = today.AddDays(-5),
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.DueDateBeforeIssueDate);
    }

    [Fact]
    public async Task IssueAsync_ShouldRejectAlreadyIssuedInvoice()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        SetupForUpdate(invoice);

        var result = await CreateSut().IssueAsync(invoice.Id, new IssueInvoiceDto
        {
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            Version = Convert.ToBase64String([1, 2, 3])
        });

        result.Error.Should().Be(InvoiceErrors.NotDraft);
    }

    // ---------- E128 balance (BRU-03) ----------

    [Fact]
    public async Task GetBalanceAsync_ShouldSubtractValidPaymentsOnly()
    {
        var invoice = BuildInvoice(InvoiceStatus.PartiallyPaid);
        invoice.Payments.Add(new Payment { Amount = 400m, Status = PaymentStatus.Completed });
        invoice.Payments.Add(new Payment { Amount = 999m, Status = PaymentStatus.Reversed });

        _repository
            .Setup(r => r.GetWithDetailsAsync(invoice.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);

        var result = await CreateSut().GetBalanceAsync(invoice.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Total.Should().Be(1000m);
        result.Data.TotalPaid.Should().Be(400m);
        result.Data.RemainingBalance.Should().Be(600m);
    }

    [Fact]
    public async Task GetBalanceAsync_ShouldReportDaysOverdue()
    {
        var invoice = BuildInvoice(InvoiceStatus.Issued);
        invoice.DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));

        _repository
            .Setup(r => r.GetWithDetailsAsync(invoice.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);

        var result = await CreateSut().GetBalanceAsync(invoice.Id);

        result.Data!.DaysOverdue.Should().BeGreaterThanOrEqualTo(10);
    }

    // ---------- E116 list (regression: derived amounts must survive paging) ----------

    [Fact]
    public async Task GetAllAsync_ShouldRequestDetailsSoPaymentsAreLoaded()
    {
        var invoice = BuildInvoice(InvoiceStatus.PartiallyPaid);
        invoice.Payments.Add(new Payment { Amount = 400m, Status = PaymentStatus.Completed });

        _repository
            .Setup(r => r.GetPagedWithDetailsAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Invoice, bool>>>(),
                It.IsAny<Func<IQueryable<Invoice>, IOrderedQueryable<Invoice>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ERP.Application.Common.Models.PaginatedList<Invoice>(
                new List<Invoice> { invoice }, 1, 1, 10));

        var result = await CreateSut().GetAllAsync(new GetInvoicesQueryDto());

        result.Items.Should().ContainSingle();
        result.Items[0].TotalPaid.Should().Be(400m);
        result.Items[0].RemainingBalance.Should().Be(600m);

        // The plain generic overload does not include payments; using it here
        // would silently report a zero balance for paid invoices.
        _repository.Verify(
            r => r.GetAllAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<Expression<Func<Invoice, bool>>>(),
                It.IsAny<Func<IQueryable<Invoice>, IOrderedQueryable<Invoice>>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ---------- E118 get ----------

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFoundWhenMissing()
    {
        _repository
            .Setup(r => r.GetWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invoice?)null);

        var result = await CreateSut().GetByIdAsync(Guid.NewGuid());

        result.Error.Should().Be(InvoiceErrors.NotFound);
    }

    // ---------- constructor guard ----------

    [Fact]
    public void Constructor_ShouldThrowWhenDependenciesAreNull()
    {
        var actRepo = () => new InvoiceServices(null!, _creditNotes.Object, _mapper);
        var actCredit = () => new InvoiceServices(_repository.Object, null!, _mapper);
        var actMapper = () => new InvoiceServices(_repository.Object, _creditNotes.Object, null!);

        actRepo.Should().Throw<ArgumentNullException>();
        actCredit.Should().Throw<ArgumentNullException>();
        actMapper.Should().Throw<ArgumentNullException>();
    }

    // ---------- helpers ----------

    private void SetupInvoiceNumberLookup()
    {
        _repository
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<Invoice, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Invoice?)null);
    }

    private void SetupForUpdate(Invoice invoice)
    {
        _repository
            .Setup(r => r.GetWithDetailsForUpdateAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(invoice);
    }

    /// <summary>
    /// Builds a draft-ready invoice with one line worth 1000 (2 × 500), so the
    /// expected total is 1000 before tax/discount.
    /// </summary>
    private static Invoice BuildInvoice(InvoiceStatus status) => new()
    {
        Id = Guid.NewGuid(),
        InvoiceNumber = "INV-20261115-001",
        Status = status,
        IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
        DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)),
        ClientId = Guid.NewGuid(),
        Subtotal = 1000m,
        TaxAmount = 0m,
        DiscountAmount = 0m,
        TotalAmount = 1000m,
        CreatedAt = DateTime.UtcNow,
        RowVersion = [1, 2, 3],
        Lines =
        [
            new InvoiceLine
            {
                Description = "Monthly bookkeeping",
                Quantity = 2m,
                UnitPrice = 500m,
                LineTotal = 1000m
            }
        ]
    };
}
