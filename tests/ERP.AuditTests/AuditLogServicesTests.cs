using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;
using ERP.Application.Repositories.Audit;
using ERP.Application.Services.Implementations.Audit;
using ERP.Domain.Entities.Audit;
using FluentAssertions;
using Moq;

namespace ERP.AuditTests;

/// <summary>
/// Unit tests for <see cref="AuditLogServices"/> covering the read-only audit
/// trail behaviour defined by SRS-AUD-003 and SRS-AUD-006.
/// </summary>
public sealed class AuditLogServicesTests
{
    private readonly Mock<IAuditLogRepository> _repository = new(MockBehavior.Strict);

    [Fact]
    public async Task GetAllAsync_ShouldReturnPagedResultMappedToDto()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var record = BuildRecord(actorId, "Invoice", "Posted");

        _repository
            .Setup(r => r.GetPagedAsync(
                It.IsAny<GetAuditLogsQueryDto>(),
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedList<AuditLog>(
                new List<AuditLog> { record },
                totalCount: 1,
                pageNumber: 1,
                pageSize: 10));

        var sut = new AuditLogServices(_repository.Object);
        var query = new GetAuditLogsQueryDto();

        // Act
        var result = await sut.GetAllAsync(query);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle();

        var item = result.Items[0];
        item.Id.Should().Be(record.Id);
        item.ActorId.Should().Be(actorId);
        item.Action.Should().Be("Posted");
        item.EntityType.Should().Be("Invoice");
        item.OccurredAt.Should().Be(record.OccurredAt);
        item.CorrelationId.Should().Be(record.CorrelationId);
    }

    [Fact]
    public async Task GetAllAsync_ShouldOmitOldAndNewValuesFromListResults()
    {
        // Arrange
        var record = BuildRecord(Guid.NewGuid(), "Payment", "Create");

        _repository
            .Setup(r => r.GetPagedAsync(
                It.IsAny<GetAuditLogsQueryDto>(),
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginatedList<AuditLog>(
                new List<AuditLog> { record },
                totalCount: 1,
                pageNumber: 1,
                pageSize: 10));

        var sut = new AuditLogServices(_repository.Object);

        // Act
        var result = await sut.GetAllAsync(new GetAuditLogsQueryDto());

        // Assert — list responses must not expose change snapshots (API §27)
        result.Items[0].OldValues.Should().BeNull();
        result.Items[0].NewValues.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ShouldThrowWhenQueryIsNull()
    {
        var sut = new AuditLogServices(_repository.Object);

        var act = () => sut.GetAllAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnFullRecordIncludingSnapshots()
    {
        // Arrange
        var record = BuildRecord(Guid.NewGuid(), "JournalEntry", "Reverse");

        _repository
            .Setup(r => r.GetByIdAsync(record.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(record);

        var sut = new AuditLogServices(_repository.Object);

        // Act
        var result = await sut.GetByIdAsync(record.Id);

        // Assert
        result.Should().NotBeNull();
        result!.OldValues.Should().Be(record.OldValues);
        result.NewValues.Should().Be(record.NewValues);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullWhenRecordDoesNotExist()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repository
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AuditLog?)null);

        var sut = new AuditLogServices(_repository.Object);

        // Act
        var result = await sut.GetByIdAsync(id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNullForEmptyIdWithoutHittingRepository()
    {
        // Arrange
        var sut = new AuditLogServices(_repository.Object);

        // Act
        var result = await sut.GetByIdAsync(Guid.Empty);

        // Assert
        result.Should().BeNull();
        _repository.Verify(
            r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public void Constructor_ShouldRejectNullRepository()
    {
        var act = () => new AuditLogServices(null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("repository");
    }

    private static AuditLog BuildRecord(Guid actorId, string entityType, string action)
    {
        return new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = Guid.NewGuid().ToString(),
            OldValues = """{"status":"Draft"}""",
            NewValues = """{"status":"Posted"}""",
            OccurredAt = DateTime.UtcNow,
            CorrelationId = Guid.NewGuid().ToString()
        };
    }
}
