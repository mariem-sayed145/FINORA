using ERP.Application.Abstractions.Identity;
using ERP.Application.Common.Models;
using ERP.Application.DTOs.Audit;
using ERP.Application.Services.Interfaces.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>
/// Read-only access to the FINORA audit trail (SRS-FR-082, SRS-AUD-003).
/// </summary>
/// <remarks>
/// Implements API endpoints E189 and E190. No create, update or delete endpoint
/// exists: audit records are append-only and are written internally by the
/// audited operations in the same transaction (SRS-AUD-004/005).
/// </remarks>
[ApiController]
[Route("api/v1/audit-logs")]
[Authorize]
public sealed class AuditController : ControllerBase
{
    private static readonly string[] AllowedSortValues =
    [
        "occurredAt",
        "action",
        "entityType"
    ];

    private readonly IAuditLogServices _services;

    public AuditController(IAuditLogServices services)
    {
        _services = services;
    }

    /// <summary>
    /// Searches the audit trail with filters, sorting and pagination (E189).
    /// </summary>
    /// <param name="query">Filter, sort and pagination parameters.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of audit records without their old/new value snapshots.</returns>
    [HttpGet]
    [Authorize(Policy = PermissionConstants.Audit.Read)]
    public async Task<ActionResult<PaginatedList<AuditLogDto>>> GetAll(
        [FromQuery] GetAuditLogsQueryDto query,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateListQuery(query);

        if (validationError is not null)
            return validationError;

        return Ok(await _services.GetAllAsync(
            query, cancellationToken));
    }

    /// <summary>
    /// Returns a single audit record including its old and new value snapshots (E190).
    /// </summary>
    /// <param name="id">Audit record identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The audit record, or 404 when it does not exist.</returns>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionConstants.Audit.Read)]
    public async Task<ActionResult<AuditLogDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _services.GetByIdAsync(
            id, cancellationToken);

        return result is null
            ? NotFound(new { error = "AUDIT_LOG_NOT_FOUND" })
            : Ok(result);
    }

    /// <summary>
    /// Validates the list query parameters shared by the search endpoint.
    /// </summary>
    /// <param name="query">The incoming query.</param>
    /// <returns>A 400 result when invalid; otherwise <c>null</c>.</returns>
    private BadRequestObjectResult? ValidateListQuery(
        GetAuditLogsQueryDto query)
    {
        if (query.PageNumber < 1)
            return BadRequest(
                "PageNumber must be greater than zero.");

        if (query.PageSize is < 1 or > GetAuditLogsQueryDto.MaximumPageSize)
            return BadRequest(
                $"PageSize must be between 1 and {GetAuditLogsQueryDto.MaximumPageSize}.");

        if (!string.IsNullOrWhiteSpace(query.SortBy) &&
            !AllowedSortValues.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(
                $"SortBy must be one of: {string.Join(", ", AllowedSortValues)}.");
        }

        if (query.From.HasValue &&
            query.To.HasValue &&
            query.From.Value > query.To.Value)
        {
            return BadRequest("From cannot be later than To.");
        }

        return null;
    }
}
