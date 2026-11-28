using ERP.Application.Services.Implementations.AI;

namespace ERP.UnitTests;

internal static class AiTestData
{
    public static AiContext Context(params decimal[] values) => new(
        "AiFinancialAnalysis",
        values.Select((value, index) => new AiFact($"Fact {index}", value, "Report", "ref")).ToList(),
        new DateOnly(2026, 1, 1),
        new DateOnly(2026, 3, 31));

    public static string Answer(string summary, params string[] recommendations) =>
        System.Text.Json.JsonSerializer.Serialize(new { summary, recommendations });
}
