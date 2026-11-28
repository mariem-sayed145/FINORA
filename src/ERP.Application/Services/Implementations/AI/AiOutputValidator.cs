using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP.Application.Common.Errors;
using ERP.Application.DTOs.AI;

namespace ERP.Application.Services.Implementations.AI;

/// <summary>The checked answer of the model, or the reason it cannot be used.</summary>
public sealed record AiValidationOutcome(AiCommentaryDto? Commentary, AiValidationDto Validation, string? Error);

/// <summary>
/// Reads the model's answer and checks it. Every number in the text must be one of the supplied facts
/// (SRS-AI-001, SRS-AI-004). Text is cleaned before it goes back to the user.
/// </summary>
public static class AiOutputValidator
{
    public const int MaximumSummaryLength = 4000;
    public const int MaximumRecommendations = 10;
    public const int MaximumRecommendationLength = 1000;

    /// <summary>Whole numbers up to this are not checked unless they carry a percent sign. They are mostly counts and days.</summary>
    private const decimal SmallNumberLimit = 31m;

    private const decimal Tolerance = 0.005m;

    // A number: digits with optional thousands commas and an optional decimal part, not glued to a letter or digit
    // (so Q3, FY2026 and the 07 in a date are not read as figures), optionally followed by a percent sign.
    private static readonly Regex NumberPattern = new(
        @"(?<![\p{L}\d])(?<int>\d{1,3}(?:,\d{3})+|\d+)(?<dec>\.\d+)?(?<pct>\s?%)?",
        RegexOptions.Compiled);

    private static readonly Regex Tags = new(@"<[^>]*>", RegexOptions.Compiled);
    private static readonly Regex Control = new(@"[\u0000-\u0008\u000B\u000C\u000E-\u001F\u007F]", RegexOptions.Compiled);

    public static AiValidationOutcome Validate(string? rawAnswer, AiContext context, AiValidationMode mode)
    {
        if (!TryRead(rawAnswer, out var summary, out var recommendations))
            return new AiValidationOutcome(null, new AiValidationDto(), AiErrors.InvalidResponse);

        summary = Clean(summary, MaximumSummaryLength);
        recommendations = recommendations
            .Select(item => Clean(item, MaximumRecommendationLength))
            .Where(item => item.Length > 0)
            .Take(MaximumRecommendations)
            .ToList();

        var allowed = AllowedValues(context);
        var allowedYears = AllowedYears(context);

        var flagged = new List<AiFlaggedItemDto>();
        foreach (var text in new[] { summary }.Concat(recommendations))
        {
            foreach (Match match in NumberPattern.Matches(text))
            {
                if (!IsAllowed(match, allowed, allowedYears))
                {
                    flagged.Add(new AiFlaggedItemDto
                    {
                        Text = match.Value.Trim(),
                        Reason = "This number does not appear in the supplied facts."
                    });
                }
            }
        }

        var distinct = flagged.DistinctBy(item => item.Text).ToList();

        var status = distinct.Count == 0 ? "Passed" : mode == AiValidationMode.Reject ? "Rejected" : "Flagged";
        var validation = new AiValidationDto { Status = status, FlaggedItems = distinct };

        if (status == "Rejected")
            return new AiValidationOutcome(null, validation, AiErrors.OutputRejected);

        return new AiValidationOutcome(
            new AiCommentaryDto { Summary = summary, Recommendations = recommendations },
            validation,
            null);
    }

    private static bool TryRead(string? raw, out string summary, out List<string> recommendations)
    {
        summary = string.Empty;
        recommendations = [];

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var text = raw.Trim();

        // Models often wrap JSON in a code fence.
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLineEnd = text.IndexOf('\n');
            text = firstLineEnd < 0 ? string.Empty : text[(firstLineEnd + 1)..];
            var closing = text.LastIndexOf("```", StringComparison.Ordinal);
            if (closing >= 0)
                text = text[..closing];
            text = text.Trim();
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("summary", out var summaryElement) ||
                summaryElement.ValueKind != JsonValueKind.String)
                return false;

            summary = summaryElement.GetString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(summary))
                return false;

            if (root.TryGetProperty("recommendations", out var list) && list.ValueKind != JsonValueKind.Null)
            {
                if (list.ValueKind != JsonValueKind.Array)
                    return false;

                foreach (var item in list.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                        return false;

                    recommendations.Add(item.GetString() ?? string.Empty);
                }
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string Clean(string text, int maxLength)
    {
        var cleaned = Control.Replace(Tags.Replace(text, string.Empty), string.Empty).Trim();
        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength];
    }

    private static List<decimal> AllowedValues(AiContext context)
    {
        var values = new List<decimal>();
        foreach (var fact in context.Facts)
        {
            var value = Math.Abs(fact.Value);
            values.Add(value);
            values.Add(Math.Round(value, 0, MidpointRounding.AwayFromZero));
            values.Add(Math.Round(value, 1, MidpointRounding.AwayFromZero));
        }

        return values;
    }

    private static HashSet<int> AllowedYears(AiContext context)
    {
        var years = new HashSet<int>();
        if (context.PeriodFrom is { } periodFrom) years.Add(periodFrom.Year);
        if (context.PeriodTo is { } periodTo) years.Add(periodTo.Year);
        return years;
    }

    private static bool IsAllowed(Match match, List<decimal> allowed, HashSet<int> allowedYears)
    {
        var hasDecimals = match.Groups["dec"].Success;
        var isPercent = match.Groups["pct"].Success;
        var digits = match.Groups["int"].Value.Replace(",", string.Empty) + match.Groups["dec"].Value;

        if (!decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            return false;

        if (!hasDecimals && !isPercent)
        {
            if (value <= SmallNumberLimit)
                return true;

            if (allowedYears.Contains((int)Math.Min(value, int.MaxValue)))
                return true;
        }

        return allowed.Any(candidate => Math.Abs(candidate - value) <= Tolerance);
    }
}
