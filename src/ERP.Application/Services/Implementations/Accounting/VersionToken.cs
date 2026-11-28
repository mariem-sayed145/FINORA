namespace ERP.Application.Services.Implementations.Accounting;

/// <summary>Reads the Version a client sends back. It is the entry's RowVersion encoded as base64.</summary>
internal static class VersionToken
{
    public static bool TryDecode(string? version, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(version))
            return false;

        try
        {
            rowVersion = Convert.FromBase64String(version);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
