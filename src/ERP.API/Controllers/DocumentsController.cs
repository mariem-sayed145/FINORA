using System.Security.Claims;
using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Exceptions;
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
    [Authorize(Policy = PermissionConstants.Documents.Upload)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        [FromForm] string category,
        [FromForm] string entityType,
        [FromForm] Guid entityId,
        [FromForm] string? description,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        if (file == null || file.Length == 0)
            return BadRequest("File is required.");

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest("Maximum file size is 10 MB.");

        await using var stream = file.OpenReadStream();

        try
        {
            var result = await _service.UploadAsync(
                stream,
                file.FileName,
                file.ContentType,
                category,
                description,
                entityType,
                entityId,
                userId,
                ct);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Lists document records using the supported filters, sorting, and pagination.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Documents.Read)]
    public async Task<IActionResult> GetAll(
        [FromQuery] DocumentQueryDto query,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
        {
            return Ok(await _service.GetAllAsync(query, ct));
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Returns one document by its identifier.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Documents.Read)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return result == null ? NotFound() : Ok(result);
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Updates the specified document.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Documents.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateDocumentDto dto,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
        {
            var result = await _service.UpdateAsync(id, dto, ct);
            return result == null ? NotFound() : Ok(result);
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Returns the content stream of the specified document.</summary>
    [HttpGet("{id:guid}/content")]
    [Authorize(Policy = PermissionConstants.Documents.Read)]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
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
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Deletes the specified document when its lifecycle rules allow it.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Documents.Delete)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        try
        {
            var result = await _service.DeleteAsync(id, userId, ct);
            return result ? NoContent() : NotFound();
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Links the document to a supported business record.</summary>
    [HttpPost("{id:guid}/associations")]
    [Authorize(Policy = PermissionConstants.Documents.Associate)]
    public async Task<IActionResult> AddAssociation(
        Guid id,
        CreateDocumentAssociationDto dto,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
        {
            var result = await _service.AddAssociationAsync(id, dto, ct);

            return result == null
                ? NotFound()
                : CreatedAtAction(nameof(GetById), new { id }, result);
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Removes a document link from the specified business record.</summary>
    [HttpDelete("{id:guid}/associations/{associationId:guid}")]
    [Authorize(Policy = PermissionConstants.Documents.Associate)]
    public async Task<IActionResult> RemoveAssociation(
        Guid id,
        Guid associationId,
        CancellationToken ct)
    {
        if (!TryGetUserId(out _))
            return Unauthorized();

        try
        {
            var result = await _service.RemoveAssociationAsync(
                id, associationId, ct);

            return result ? NoContent() : NotFound();
        }
        catch (ForbiddenAccessException)
        {
            return Forbid();
        }
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}
