using System.Text.Json;

namespace ERP.Infrastructure.Persistence.Seeding;

internal static class JsonSeedReader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<List<T>> ReadAsync<T>(string fileName, CancellationToken cancellationToken)
    {
        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            "Persistence",
            "Seeding",
            "Data",
            fileName);

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Seed data file '{fileName}' was not found.", filePath);

        await using var stream = File.OpenRead(filePath);

        return await JsonSerializer.DeserializeAsync<List<T>>(stream, Options, cancellationToken)
            ?? throw new InvalidDataException($"Seed data file '{filePath}' is empty or invalid.");
    }
}
