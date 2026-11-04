using ERP.Application.Services.Documents;
using Microsoft.Extensions.Configuration;

namespace ERP.Infrastructure.Services.Documents;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _storagePath;

    public LocalFileStorage(IConfiguration configuration)
    {
        _storagePath = configuration["FileStorage:Path"]
            ?? Path.Combine(AppContext.BaseDirectory, "uploads");

        Directory.CreateDirectory(_storagePath);
    }

    public async Task<string> SaveAsync(
        Stream fileStream,
        string fileName,
        CancellationToken ct = default)
    {
        var storageKey = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        var path = GetPath(storageKey);

        await using var output = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            true);

        await fileStream.CopyToAsync(output, ct);

        return storageKey;
    }

    public Task<Stream?> OpenReadAsync(
        string storageKey,
        CancellationToken ct = default)
    {
        var path = GetPath(storageKey);

        if (!File.Exists(path))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            true);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken ct = default)
    {
        var path = GetPath(storageKey);

        if (File.Exists(path))
            File.Delete(path);

        return Task.CompletedTask;
    }

    private string GetPath(string storageKey)
    {
        if (Path.GetFileName(storageKey) != storageKey)
            throw new InvalidOperationException("Invalid storage key.");

        return Path.Combine(_storagePath, storageKey);
    }
}