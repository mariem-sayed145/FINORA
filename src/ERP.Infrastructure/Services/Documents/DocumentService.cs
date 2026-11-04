using ERP.Application.DTOs.Documents;
using ERP.Application.Services.Documents;
using ERP.Domain.Entities.Documents;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Services.Documents;

public sealed class DocumentService : IDocumentService
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
    [
        ".pdf", ".doc", ".docx", ".xls", ".xlsx",
        ".png", ".jpg", ".jpeg", ".txt"
    ];

    private readonly FinoraDbContext _context;
    private readonly IFileStorage _storage;

    public DocumentService(
        FinoraDbContext context,
        IFileStorage storage)
    {
        _context = context;
        _storage = storage;
    }

    public async Task<DocumentDto> UploadAsync(
        Stream file,
        string fileName,
        string contentType,
        string category,
        string? description,
        string entityType,
        Guid entityId,
        Guid uploadedBy,
        CancellationToken ct = default)
    {
        ValidateFile(fileName, category);

        if (!await ParentExistsAsync(entityType, entityId))
            throw new KeyNotFoundException("Parent entity not found.");

        var storageKey = await _storage.SaveAsync(file, fileName, ct);

        try
        {
            var document = new Document
            {
                FileName = Path.GetFileName(fileName),
                ContentType = contentType,
                FileSizeBytes = file.CanSeek ? file.Length : 0,
                StorageKey = storageKey,
                Description = description,
                Category = category,
                IsDeleted = false
            };

            var link = new DocumentLink
            {
                DocumentId = document.Id,
                Document = document,
                EntityType = entityType,
                EntityId = entityId
            };

            _context.Documents.Add(document);
            _context.DocumentLinks.Add(link);

            await _context.SaveChangesAsync(ct);

            return await MapAsync(document.Id, ct)
                ?? throw new InvalidOperationException("Upload failed.");
        }
        catch
        {
            await _storage.DeleteAsync(storageKey, ct);
            throw;
        }
    }

    public async Task<DocumentPageDto> GetAllAsync(
        DocumentQueryDto query,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query.EntityType) ||
            query.EntityId == Guid.Empty)
            throw new ArgumentException(
                "EntityType and EntityId are required.");

        var page = Math.Max(1, query.PageNumber);
        var size = Math.Clamp(query.PageSize, 1, 100);

        var documents = _context.Documents
            .Include(x => x.Links)
            .Where(x => !x.IsDeleted)
            .Where(x => x.Links.Any(l =>
                l.EntityType == query.EntityType &&
                l.EntityId == query.EntityId));

        if (!string.IsNullOrWhiteSpace(query.Category))
            documents = documents.Where(x =>
                x.Category == query.Category);

        if (query.UploadedBy.HasValue)
            documents = documents.Where(x =>
                EF.Property<Guid>(x, "CreatedBy") == query.UploadedBy.Value);

        if (query.From.HasValue)
            documents = documents.Where(x =>
                EF.Property<DateTime>(x, "CreatedAt") >= query.From.Value);

        if (query.To.HasValue)
            documents = documents.Where(x =>
                EF.Property<DateTime>(x, "CreatedAt") <= query.To.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
            documents = documents.Where(x =>
                x.FileName.Contains(query.Search));

        documents = query.SortBy.ToLowerInvariant() switch
        {
            "name" => query.Descending
                ? documents.OrderByDescending(x => x.FileName)
                : documents.OrderBy(x => x.FileName),

            "sizebytes" => query.Descending
                ? documents.OrderByDescending(x => x.FileSizeBytes)
                : documents.OrderBy(x => x.FileSizeBytes),

            _ => query.Descending
                ? documents.OrderByDescending(
                    x => EF.Property<DateTime>(x, "CreatedAt"))
                : documents.OrderBy(
                    x => EF.Property<DateTime>(x, "CreatedAt"))
        };

        var total = await documents.CountAsync(ct);

        var items = await documents
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        var result = new DocumentPageDto
        {
            TotalCount = total,
            PageNumber = page,
            PageSize = size
        };

        foreach (var item in items)
        {
            var dto = await MapAsync(item.Id, ct);
            if (dto != null)
                result.Items.Add(dto);
        }

        return result;
    }

    public Task<DocumentDto?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return MapAsync(id, ct);
    }

    public async Task<DocumentDto?> UpdateAsync(
        Guid id,
        UpdateDocumentDto dto,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .Include(x => x.Links)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return null;

        if (!string.IsNullOrWhiteSpace(dto.Name))
            document.FileName = Path.GetFileName(dto.Name);

        if (dto.Category != null)
            document.Category = dto.Category;

        if (dto.Description != null)
            document.Description = dto.Description;

        await _context.SaveChangesAsync(ct);

        return await MapAsync(id, ct);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)?> DownloadAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return null;

        var stream = await _storage.OpenReadAsync(document.StorageKey, ct);

        if (stream == null)
            throw new FileNotFoundException("Stored file not found.");

        return (
            stream,
            document.FileName,
            document.ContentType ?? "application/octet-stream"
        );
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid deletedBy,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return false;

        document.IsDeleted = true;
        document.DeletedAt = DateTime.UtcNow;
        document.DeletedBy = deletedBy;

        await _context.SaveChangesAsync(ct);

        return true;
    }

    public async Task<DocumentAssociationDto?> AddAssociationAsync(
        Guid documentId,
        CreateDocumentAssociationDto dto,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .FirstOrDefaultAsync(
                x => x.Id == documentId && !x.IsDeleted, ct);

        if (document == null)
            return null;

        if (!await ParentExistsAsync(dto.EntityType, dto.EntityId))
            throw new KeyNotFoundException("Parent entity not found.");

        var exists = await _context.DocumentLinks.AnyAsync(x =>
            x.DocumentId == documentId &&
            x.EntityType == dto.EntityType &&
            x.EntityId == dto.EntityId, ct);

        if (exists)
            throw new InvalidOperationException("Association already exists.");

        var link = new DocumentLink
        {
            DocumentId = documentId,
            EntityType = dto.EntityType,
            EntityId = dto.EntityId
        };

        _context.DocumentLinks.Add(link);
        await _context.SaveChangesAsync(ct);

        return new DocumentAssociationDto
        {
            AssociationId = link.Id,
            EntityType = link.EntityType,
            EntityId = link.EntityId
        };
    }

    public async Task<bool> RemoveAssociationAsync(
        Guid documentId,
        Guid associationId,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .Include(x => x.Links)
            .FirstOrDefaultAsync(
                x => x.Id == documentId && !x.IsDeleted, ct);

        if (document == null)
            return false;

        var link = document.Links
            .FirstOrDefault(x => x.Id == associationId);

        if (link == null)
            return false;

        if (document.Links.Count <= 1)
            throw new InvalidOperationException(
                "Cannot remove the last association. Delete the document instead.");

        _context.DocumentLinks.Remove(link);
        await _context.SaveChangesAsync(ct);

        return true;
    }

    private async Task<bool> ParentExistsAsync(
    string entityType,
    Guid entityId)
    {
        var entity = _context.Model.GetEntityTypes()
            .FirstOrDefault(x =>
                x.ClrType.Name.Equals(
                    entityType,
                    StringComparison.OrdinalIgnoreCase));

        if (entity == null)
            throw new ArgumentException("Unsupported entity type.");

        var result = await _context.FindAsync(
            entity.ClrType,
            new object[] { entityId });

        return result != null;
    }

    private static void ValidateFile(
        string fileName,
        string category)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
            throw new ArgumentException("File extension is not allowed.");

        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.");
    }

    private async Task<DocumentDto?> MapAsync(
        Guid id,
        CancellationToken ct)
    {
        var document = await _context.Documents
            .Include(x => x.Links)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (document == null)
            return null;

        return new DocumentDto
        {
            Id = document.Id,
            Name = document.FileName,
            Category = document.Category,
            ContentType = document.ContentType,
            SizeBytes = document.FileSizeBytes,
            UploadedAt = EF.Property<DateTime>(document, "CreatedAt"),
            UploadedBy = EF.Property<Guid>(document, "CreatedBy"),
            Description = document.Description,
            IsDeleted = document.IsDeleted,

            Associations = document.Links.Select(x =>
                new DocumentAssociationDto
                {
                    AssociationId = x.Id,
                    EntityType = x.EntityType,
                    EntityId = x.EntityId
                }).ToList()
        };
    }
}