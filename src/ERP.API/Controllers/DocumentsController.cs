using System.Security.Claims;
using ERP.Application.DTOs.Documents;
using ERP.Application.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>Manages uploaded documents and their links to business records.</summary>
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

    /// <summary>Stores an uploaded file and its document metadata.</summary>
    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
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

    /// <summary>Lists document records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DocumentQueryDto query,
        CancellationToken ct)
    {
        return Ok(await _service.GetAllAsync(query, ct));
    }

    /// <summary>Returns one document by its identifier.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Updates the specified document.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDocumentDto dto,
        CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, dto, ct);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Returns the content stream of the specified document.</summary>
    [HttpGet("{id:guid}/content")]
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

    /// <summary>Deletes the specified document when its lifecycle rules allow it.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken ct)
    {
        var result = await _service.DeleteAsync(id, GetUserId(), ct);

        return result ? NoContent() : NotFound();
    }

    /// <summary>Links the document to a supported business record.</summary>
    [HttpPost("{id:guid}/associations")]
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

    /// <summary>Removes a document link from the specified business record.</summary>
    [HttpDelete("{id:guid}/associations/{associationId:guid}")]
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