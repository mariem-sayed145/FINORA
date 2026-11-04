using ERP.Application.DTOs.Documents;

namespace ERP.Application.Services.Documents;

public interface IDocumentService
{
    Task<DocumentDto> UploadAsync(
        Stream file,
        string fileName,
        string contentType,
        string category,
        string? description,
        string entityType,
        Guid entityId,
        Guid uploadedBy,
        CancellationToken ct = default);

    Task<DocumentPageDto> GetAllAsync(
        DocumentQueryDto query,
        CancellationToken ct = default);

    Task<DocumentDto?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);

    Task<DocumentDto?> UpdateAsync(
        Guid id,
        UpdateDocumentDto dto,
        CancellationToken ct = default);

    Task<(Stream Stream, string FileName, string ContentType)?> DownloadAsync(
        Guid id,
        CancellationToken ct = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid deletedBy,
        CancellationToken ct = default);

    Task<DocumentAssociationDto?> AddAssociationAsync(
        Guid documentId,
        CreateDocumentAssociationDto dto,
        CancellationToken ct = default);

    Task<bool> RemoveAssociationAsync(
        Guid documentId,
        Guid associationId,
        CancellationToken ct = default);
}