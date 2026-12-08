using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Exceptions;
using ERP.Application.DTOs.Documents;
using ERP.Application.Services.Documents;
using ERP.Domain.Entities.Documents;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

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
    private readonly ICurrentUser? _currentUser;

    public DocumentService(
        FinoraDbContext context,
        IFileStorage storage,
        ICurrentUser? currentUser = null)
    {
        _context = context;
        _storage = storage;
        _currentUser = currentUser;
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

        if (!IsSupportedParentType(entityType))
            throw new ArgumentException("Unsupported entity type.");

        if (!await CanAccessParentAsync(entityType, entityId, ct))
            throw new ForbiddenAccessException("You do not have access to upload documents for this resource.");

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
                CreatedBy = uploadedBy,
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

        if (!await CanAccessParentAsync(query.EntityType, query.EntityId, ct))
            throw new ForbiddenAccessException("You do not have access to documents for this resource.");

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

    public async Task<DocumentDto?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var document = await _context.Documents
            .Include(x => x.Links)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return null;

        if (!await CanReadDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have access to view this document.");

        return await MapAsync(id, ct);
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

        if (!await CanModifyDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have permission to update this document.");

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
            .Include(x => x.Links)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return null;

        if (!await CanReadDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have access to download this document.");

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
            .Include(x => x.Links)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, ct);

        if (document == null)
            return false;

        if (!await CanModifyDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have permission to delete this document.");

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
            .Include(x => x.Links)
            .FirstOrDefaultAsync(
                x => x.Id == documentId && !x.IsDeleted, ct);

        if (document == null)
            return null;

        if (!await CanModifyDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have permission to associate this document.");

        if (!IsSupportedParentType(dto.EntityType))
            throw new ArgumentException("Unsupported entity type.");

        if (!await CanAccessParentAsync(dto.EntityType, dto.EntityId, ct))
            throw new ForbiddenAccessException("You do not have access to the target parent entity.");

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
            .FirstOrDefaultAsync(x => x.Id == documentId && !x.IsDeleted, ct);

        if (document == null)
            return false;

        if (!await CanModifyDocumentAsync(document, ct))
            throw new ForbiddenAccessException("You do not have permission to remove associations from this document.");

        var link = document.Links.FirstOrDefault(x => x.Id == associationId);
        if (link == null)
            return false;

        _context.DocumentLinks.Remove(link);
        await _context.SaveChangesAsync(ct);

        return true;
    }

    private bool IsPrivilegedOversight() =>
        _currentUser is { IsAuthenticated: true } &&
        (_currentUser.IsInRole(RoleConstants.Admin) ||
         _currentUser.IsInRole(RoleConstants.Management));

    private async Task<bool> CanReadDocumentAsync(Document document, CancellationToken ct)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsPrivilegedOversight())
            return true;

        if (_currentUser.UserId is { } userId && document.CreatedBy == userId)
            return true;

        foreach (var link in document.Links)
        {
            if (await CanAccessParentAsync(link.EntityType, link.EntityId, ct))
                return true;
        }

        return false;
    }

    private async Task<bool> CanModifyDocumentAsync(Document document, CancellationToken ct)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsPrivilegedOversight())
            return true;

        if (_currentUser.UserId is { } userId && document.CreatedBy == userId)
            return true;

        if (_currentUser.IsInRole(RoleConstants.Manager) && _currentUser.EmployeeId.HasValue)
        {
            foreach (var link in document.Links.Where(l =>
                l.EntityType.Equals("TaskItem", StringComparison.OrdinalIgnoreCase) ||
                l.EntityType.Equals("Assignment", StringComparison.OrdinalIgnoreCase)))
            {
                if (await CanAccessParentAsync(link.EntityType, link.EntityId, ct))
                    return true;
            }
        }

        return false;
    }

    private async Task<bool> CanAccessParentAsync(
        string entityType,
        Guid entityId,
        CancellationToken ct)
    {
        if (_currentUser is not { IsAuthenticated: true })
            return false;

        if (IsPrivilegedOversight())
            return true;

        var employeeId = _currentUser.EmployeeId;

        if (entityType.Equals("TaskItem", StringComparison.OrdinalIgnoreCase))
        {
            if (!employeeId.HasValue)
                return false;

            return await _context.TaskItems.AnyAsync(t =>
                t.Id == entityId &&
                (t.AssigneeId == employeeId.Value ||
                 (_currentUser.IsInRole(RoleConstants.Manager) && t.Assignment.ManagerId == employeeId.Value)),
                ct);
        }

        if (entityType.Equals("Assignment", StringComparison.OrdinalIgnoreCase))
        {
            if (!employeeId.HasValue)
                return false;

            return await _context.Assignments.AnyAsync(a =>
                a.Id == entityId &&
                ((_currentUser.IsInRole(RoleConstants.Manager) && a.ManagerId == employeeId.Value) ||
                 a.Tasks.Any(t => t.AssigneeId == employeeId.Value)),
                ct);
        }

        if (entityType.Equals("Lead", StringComparison.OrdinalIgnoreCase) ||
            entityType.Equals("Opportunity", StringComparison.OrdinalIgnoreCase) ||
            entityType.Equals("Client", StringComparison.OrdinalIgnoreCase))
        {
            return _currentUser.IsInRole(RoleConstants.Sales);
        }

        if (entityType.Equals("Contract", StringComparison.OrdinalIgnoreCase) ||
            entityType.Equals("ContractService", StringComparison.OrdinalIgnoreCase))
        {
            return _currentUser.IsInRole(RoleConstants.Sales) ||
                   _currentUser.IsInRole(RoleConstants.Finance);
        }

        if (entityType.Equals("Invoice", StringComparison.OrdinalIgnoreCase) ||
            entityType.Equals("Payment", StringComparison.OrdinalIgnoreCase) ||
            entityType.Equals("JournalEntry", StringComparison.OrdinalIgnoreCase))
        {
            return _currentUser.IsInRole(RoleConstants.Finance);
        }

        if (entityType.Equals("Expense", StringComparison.OrdinalIgnoreCase))
        {
            if (_currentUser.IsInRole(RoleConstants.Finance))
                return true;

            return employeeId.HasValue && await _context.Expenses.AnyAsync(
                e => e.Id == entityId && e.EmployeeId == employeeId.Value, ct);
        }

        if (entityType.Equals("Employee", StringComparison.OrdinalIgnoreCase))
        {
            return _currentUser.IsInRole(RoleConstants.HR) ||
                   (employeeId.HasValue && employeeId.Value == entityId);
        }

        if (entityType.Equals("Department", StringComparison.OrdinalIgnoreCase))
        {
            return _currentUser.IsInRole(RoleConstants.HR);
        }

        return false;
    }

    private static readonly HashSet<string> SupportedParentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TaskItem", "Assignment", "Lead", "Opportunity", "Client",
        "Contract", "ContractService", "Invoice", "Payment",
        "JournalEntry", "Expense", "Employee", "Department"
    };

    private static bool IsSupportedParentType(string entityType) =>
        !string.IsNullOrWhiteSpace(entityType) && SupportedParentTypes.Contains(entityType);

    private async Task<bool> ParentExistsAsync(
        string entityType,
        Guid entityId)
    {
        if (!IsSupportedParentType(entityType))
            throw new ArgumentException("Unsupported entity type.");

        if (entityType.Equals("TaskItem", StringComparison.OrdinalIgnoreCase))
            return await _context.TaskItems.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Assignment", StringComparison.OrdinalIgnoreCase))
            return await _context.Assignments.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Lead", StringComparison.OrdinalIgnoreCase))
            return await _context.Leads.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Opportunity", StringComparison.OrdinalIgnoreCase))
            return await _context.Opportunities.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Client", StringComparison.OrdinalIgnoreCase))
            return await _context.Clients.AnyAsync(x => x.Id == entityId && !x.IsDeleted);

        if (entityType.Equals("Contract", StringComparison.OrdinalIgnoreCase))
            return await _context.Contracts.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("ContractService", StringComparison.OrdinalIgnoreCase))
            return await _context.ContractServices.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Invoice", StringComparison.OrdinalIgnoreCase))
            return await _context.Invoices.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Payment", StringComparison.OrdinalIgnoreCase))
            return await _context.Payments.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("JournalEntry", StringComparison.OrdinalIgnoreCase))
            return await _context.JournalEntries.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Expense", StringComparison.OrdinalIgnoreCase))
            return await _context.Expenses.AnyAsync(x => x.Id == entityId);

        if (entityType.Equals("Employee", StringComparison.OrdinalIgnoreCase))
            return await _context.Employees.AnyAsync(x => x.Id == entityId && !x.IsDeleted);

        if (entityType.Equals("Department", StringComparison.OrdinalIgnoreCase))
            return await _context.Departments.AnyAsync(x => x.Id == entityId);

        throw new ArgumentException("Unsupported entity type.");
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
