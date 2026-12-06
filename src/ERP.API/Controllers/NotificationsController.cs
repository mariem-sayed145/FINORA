using System.Security.Claims;
using ERP.Application.DTOs.Notifications;
using ERP.Application.Services.Interfaces.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.API.Controllers;

/// <summary>
/// The signed-in user's own notifications. Every endpoint is limited to the caller's notifications, so no extra permission is required.
/// </summary>
[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationServices _services;

    public NotificationsController(INotificationServices services)
    {
        _services = services;
    }

    // E184: Get notifications
    /// <summary>Lists the signed-in user's notifications.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetNotificationsQueryDto query,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        if (query.PageNumber < 1 || query.PageSize < 1 ||
            query.PageSize > 100)
            return BadRequest("Invalid pagination values.");

        if (query.CreatedFrom.HasValue &&
            query.CreatedTo.HasValue &&
            query.CreatedFrom > query.CreatedTo)
            return BadRequest("Invalid date range.");

        if (!string.IsNullOrWhiteSpace(query.Priority))
            return BadRequest(
                "Priority filtering is not supported by the current Notification entity.");

        if (!string.IsNullOrWhiteSpace(query.SortBy) &&
            !query.SortBy.Equals(
                "createdAt",
                StringComparison.OrdinalIgnoreCase))
            return BadRequest("Invalid sortBy value.");

        var result = await _services.GetAllAsync(
            userId,
            query,
            ct);

        return Ok(result);
    }

    // E185: Get notification by ID
    /// <summary>Gets one of the signed-in user's notifications.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _services.GetByIdAsync(
            id,
            userId,
            ct);

        return result == null
            ? NotFound()
            : Ok(result);
    }

    // E186: Mark one notification as read
    /// <summary>Marks a notification as read.</summary>
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(
        Guid id,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _services.MarkAsReadAsync(
            id,
            userId,
            ct);

        return result == null
            ? NotFound()
            : Ok(result);
    }

    // E187: Mark all notifications as read
    /// <summary>Marks all of the signed-in user's notifications as read.</summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(
        [FromBody] MarkAllNotificationsReadDto? dto,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        dto ??= new MarkAllNotificationsReadDto();

        var updatedCount = await _services.MarkAllAsReadAsync(
            userId,
            dto,
            ct);

        return Ok(new MarkAllNotificationsReadResponseDto
        {
            UpdatedCount = updatedCount
        });
    }

    // E188: Get unread count
    /// <summary>Returns the number of unread notifications.</summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var count = await _services.GetUnreadCountAsync(
            userId,
            ct);

        return Ok(new UnreadNotificationsCountDto
        {
            UnreadCount = count
        });
    }

    private bool TryGetUserId(out Guid userId)
    {
        var userIdValue = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        return Guid.TryParse(userIdValue, out userId);
    }
}