using ERP.Application.Common.Errors;
using ERP.Application.Services.Implementations.AI;
using FluentAssertions;

namespace ERP.UnitTests;

public class AiOutputValidatorTests
{
    private static AiValidationOutcome Run(string answer, AiValidationMode mode = AiValidationMode.Flag, params decimal[] facts) =>
        AiOutputValidator.Validate(answer, AiTestData.Context(facts), mode);

    [Fact]
    public void NumbersFromFacts_Pass()
    {
        var outcome = Run(AiTestData.Answer("Revenue was 125,000.50 and expenses 40000."), AiValidationMode.Flag, 125000.50m, 40000m);

        outcome.Error.Should().BeNull();
        outcome.Validation.Status.Should().Be("Passed");
    }

    [Fact]
    public void InventedNumber_IsFlagged()
    {
        var outcome = Run(AiTestData.Answer("Profit was 99,999.", "Cut costs by 15%."), AiValidationMode.Flag, 125000m);

        outcome.Validation.Status.Should().Be("Flagged");
        outcome.Validation.FlaggedItems.Select(i => i.Text).Should().Contain(["99,999", "15%"]);
        outcome.Commentary.Should().NotBeNull();
    }

    [Fact]
    public void InventedNumber_InRejectMode_IsRejected()
    {
        var outcome = Run(AiTestData.Answer("Profit was 99,999."), AiValidationMode.Reject, 125000m);

        outcome.Error.Should().Be(AiErrors.OutputRejected);
        outcome.Commentary.Should().BeNull();
    }

    [Fact]
    public void SmallCountsAndPeriodYear_AreNotChecked()
    {
        var outcome = Run(AiTestData.Answer("Over 3 months of 2026, 12 invoices were late."), AiValidationMode.Flag, 500m);

        outcome.Validation.Status.Should().Be("Passed");
    }

    [Fact]
    public void RoundedFactValue_Passes()
    {
        Run(AiTestData.Answer("About 1235 in total."), AiValidationMode.Flag, 1234.56m).Validation.Status.Should().Be("Passed");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[1,2]")]
    [InlineData("{\"summary\": 5}")]
    [InlineData("{\"recommendations\": []}")]
    [InlineData("{\"summary\": \"ok\", \"recommendations\": [1]}")]
    public void BadShape_IsInvalidResponse(string answer)
    {
        Run(answer, AiValidationMode.Flag, 10m).Error.Should().Be(AiErrors.InvalidResponse);
    }

    [Fact]
    public void CodeFence_IsStripped()
    {
        var fenced = "```json\n" + AiTestData.Answer("Fine.") + "\n```";

        Run(fenced, AiValidationMode.Flag, 10m).Commentary!.Summary.Should().Be("Fine.");
    }

    [Fact]
    public void Html_IsRemovedFromText()
    {
        var outcome = Run(AiTestData.Answer("<script>alert(1)</script>Safe text."), AiValidationMode.Flag, 10m);

        outcome.Commentary!.Summary.Should().NotContain("<").And.Contain("Safe text.");
    }

    [Fact]
    public void LongRecommendationList_IsLimited()
    {
        var items = Enumerable.Range(0, 30).Select(i => $"Item {i}").ToArray();

        Run(AiTestData.Answer("ok", items), AiValidationMode.Flag, 10m).Commentary!.Recommendations
            .Should().HaveCount(AiOutputValidator.MaximumRecommendations);
    }
}
