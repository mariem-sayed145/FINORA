using System.Security.Claims;
using ERP.Application.DTOs.Documents;
using ERP.Application.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ERP.Application.Common.Security;

namespace ERP.API.Controllers;

/// <summary>
/// Uploads, lists, downloads and links documents to business entities.
/// </summary>
[ApiController]
[Route("api/v1/documents")]
[Authorize]
public sealed class DocumentsController : ControllerBase
{
    private readonly IDocumentService _service;

    public DocumentsController(IDocumentService service)
    {
        _service = service;
    }

    /// <summary>Uploads a document (max 10 MB) and links it to a business entity.</summary>
    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    [Authorize(Policy = Permissions.Documents.DocumentsUpload)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromForm] string category,
        [FromForm] string entityType,
        [FromForm] Guid entityId,
        [FromForm] string? description,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest("File is required.");

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("Maximum file size is 10 MB.");

        await using var stream = file.OpenReadStream();

        var result = await _service.UploadAsync(
            stream,
            file.FileName,
            file.ContentType,
            category,
            description,
            entityType,
            entityId,
            GetUserId(),
            ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    /// <summary>Lists documents with filtering and paging.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.Documents.DocumentsRead)]
    public async Task<IActionResult> GetAll(
        [FromQuery] DocumentQueryDto query,
        CancellationToken ct)
    {
        return Ok(await _service.GetAllAsync(query, ct));
    }

    /// <summary>Gets document metadata.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Documents.DocumentsRead)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Updates document metadata.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Documents.DocumentsUpdate)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDocumentDto dto,
        CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, dto, ct);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Downloads the document content.</summary>
    [HttpGet("{id:guid}/content")]
    [Authorize(Policy = Permissions.Documents.DocumentsRead)]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.DownloadAsync(id, ct);

        if (result == null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";

        return File(
            result.Value.Stream,
            result.Value.ContentType,
            result.Value.FileName);
    }

    /// <summary>Deletes a document.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.Documents.DocumentsDelete)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.DeleteAsync(id, GetUserId(), ct);

        return result ? NoContent() : NotFound();
    }

    /// <summary>Links a document to another business entity.</summary>
    [HttpPost("{id:guid}/associations")]
    [Authorize(Policy = Permissions.Documents.DocumentsUpdate)]
    public async Task<IActionResult> AddAssociation(
        Guid id,
        CreateDocumentAssociationDto dto,
        CancellationToken ct)
    {
        var result = await _service.AddAssociationAsync(id, dto, ct);

        return result == null
            ? NotFound()
            : CreatedAtAction(nameof(GetById), new { id }, result);
    }

    /// <summary>Removes a link between a document and an entity.</summary>
    [HttpDelete("{id:guid}/associations/{associationId:guid}")]
    [Authorize(Policy = Permissions.Documents.DocumentsUpdate)]
    public async Task<IActionResult> RemoveAssociation(
        Guid id,
        Guid associationId,
        CancellationToken ct)
    {
        var result = await _service.RemoveAssociationAsync(
            id, associationId, ct);

        return result ? NoContent() : NotFound();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(value, out var id))
            throw new UnauthorizedAccessException();

        return id;
    }
}