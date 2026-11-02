using ERP.Domain.Entities.CRM;

namespace ERP.Application.Services.Implementations.CRM;

internal static class ClientIdentityMatcher
{
    public static IReadOnlyList<string> GetMatchedAttributes(
        Client client,
        string? companyName,
        string? email,
        string? phone,
        string? identifier = null)
    {
        var matches = new List<string>();
        var normalizedCompanyName = NormalizeText(companyName);
        var normalizedEmail = NormalizeText(email);
        var normalizedPhone = NormalizePhone(phone);
        var normalizedIdentifier = NormalizeText(identifier);

        if (normalizedCompanyName is not null &&
            (NormalizeText(client.Name) == normalizedCompanyName ||
             NormalizeText(client.LegalName) == normalizedCompanyName))
            matches.Add("companyName");

        if (normalizedIdentifier is not null &&
            NormalizeText(client.TaxNumber) == normalizedIdentifier)
            matches.Add("identifier");

        if (normalizedEmail is not null &&
            NormalizeText(client.Email) == normalizedEmail)
            matches.Add("email");

        if (normalizedPhone is not null &&
            NormalizePhone(client.PhoneNumber) == normalizedPhone)
            matches.Add("phone");

        return matches;
    }

    private static string? NormalizeText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }
}
