namespace ERP.Application.Services.Documents;

public interface IFileStorage
{
    Task<string> SaveAsync(
        Stream fileStream,
        string fileName,
        CancellationToken ct = default);

    Task<Stream?> OpenReadAsync(
        string storageKey,
        CancellationToken ct = default);

    Task DeleteAsync(
        string storageKey,
        CancellationToken ct = default);
}