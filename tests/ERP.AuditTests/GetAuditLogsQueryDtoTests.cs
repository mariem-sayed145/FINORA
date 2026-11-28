using ERP.Application.DTOs.Audit;
using FluentAssertions;

namespace ERP.AuditTests;

/// <summary>
/// Unit tests for the defaults and limits of
/// <see cref="GetAuditLogsQueryDto"/> (SRS-API-004, SRS-API-005).
/// </summary>
public sealed class GetAuditLogsQueryDtoTests
{
    [Fact]
    public void Defaults_ShouldMatchApiConventions()
    {
        var dto = new GetAuditLogsQueryDto();

        dto.PageNumber.Should().Be(1);
        dto.PageSize.Should().Be(10);
        dto.SortBy.Should().Be("occurredAt");
        dto.Descending.Should().BeTrue();
    }

    [Fact]
    public void MaximumPageSize_ShouldBeOneHundred()
    {
        GetAuditLogsQueryDto.MaximumPageSize.Should().Be(100);
    }
}
