using ERP.Application.Common.Models;
using ERP.Application.Abstractions.Notifications;
using ERP.Application.DTOs.Notifications;
using ERP.Application.Repositories.Notifications;
using ERP.Application.Services.Interfaces.Notifications;
using ERP.Domain.Entities.Notifications;
using Microsoft.Extensions.Logging;

namespace ERP.Application.Services.Implementations.Notifications;

public sealed class NotificationServices : INotificationServices
{
    private readonly IUserNotificationRepository _repository;
    private readonly IUserNotificationPublisher _publisher;
    private readonly ILogger<NotificationServices> _logger;

    public NotificationServices(
        IUserNotificationRepository repository,
        IUserNotificationPublisher publisher,
        ILogger<NotificationServices> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task CreateAndPublishAsync(
        string type, string title, string message, string? relatedEntityType,
        Guid? relatedEntityId, IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var recipients = userIds.Where(userId => userId != Guid.Empty).Distinct().ToArray();
        if (recipients.Length == 0)
            return;

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Type = type,
            Title = title,
            Message = message,
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId,
            CreatedAt = DateTime.UtcNow
        };
        await _repository.CreateAsync(notification, recipients, ct);

        foreach (var userId in recipients)
        {
            try
            {
                await _publisher.PublishAsync(userId, new NotificationDto
                {
                    Id = notification.Id,
                    Type = notification.Type,
                    Title = notification.Title,
                    Message = notification.Message,
                    RelatedEntityType = notification.RelatedEntityType,
                    RelatedEntityId = notification.RelatedEntityId,
                    CreatedAt = notification.CreatedAt,
                    IsRead = false
                }, ct);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogWarning(exception, "Realtime delivery failed for notification {NotificationId}.", notification.Id);
            }
        }
    }

    public async Task<PaginatedList<NotificationDto>> GetAllAsync(
        Guid userId,
        GetNotificationsQueryDto query,
        CancellationToken ct = default)
    {
        var result = await _repository.GetPagedForUserAsync(
            userId,
            query.PageNumber,
            query.PageSize,
            query.IsRead,
            Normalize(query.Type),
            query.CreatedFrom,
            query.CreatedTo,
            query.SortBy,
            query.Descending,
            ct);

        var items = result.Items
            .Select(Map)
            .ToList();

        return new PaginatedList<NotificationDto>(
            items,
            result.TotalCount,
            result.PageNumber,
            result.PageSize);
    }

    public async Task<NotificationDto?> GetByIdAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default)
    {
        var notification = await _repository.GetForUserAsync(
            id,
            userId,
            ct);

        return notification == null
            ? null
            : Map(notification);
    }

    public async Task<NotificationDto?> MarkAsReadAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default)
    {
        var notification = await _repository.GetForUserAsync(
            id,
            userId,
            ct);

        if (notification == null)
            return null;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;

            await _repository.SaveChangesAsync(ct);
        }

        return Map(notification);
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        MarkAllNotificationsReadDto dto,
        CancellationToken ct = default)
    {
        var updatedCount = await _repository.MarkAllAsReadAsync(
            userId,
            dto.Before,
            ct);

        if (updatedCount > 0)
            await _repository.SaveChangesAsync(ct);

        return updatedCount;
    }

    public Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        return _repository.GetUnreadCountAsync(userId, ct);
    }

    private static NotificationDto Map(UserNotification userNotification)
    {
        var notification = userNotification.Notification;

        return new NotificationDto
        {
            Id = notification.Id,
            Type = notification.Type,
            Title = notification.Title,
            Message = notification.Message,
            RelatedEntityType = notification.RelatedEntityType,
            RelatedEntityId = notification.RelatedEntityId,
            CreatedAt = notification.CreatedAt,
            IsRead = userNotification.IsRead,
            ReadAt = userNotification.ReadAt
        };
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
