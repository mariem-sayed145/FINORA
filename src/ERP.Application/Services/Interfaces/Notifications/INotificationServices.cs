using ERP.Application.Common.Models;
using ERP.Application.DTOs.Notifications;

namespace ERP.Application.Services.Interfaces.Notifications;

public interface INotificationServices
{
    /// <summary>Persists a notification for its recipients, then attempts realtime delivery.</summary>
    Task CreateAndPublishAsync(
        string type, string title, string message, string? relatedEntityType,
        Guid? relatedEntityId, IReadOnlyCollection<Guid> userIds, CancellationToken ct = default);

    Task<PaginatedList<NotificationDto>> GetAllAsync(
        Guid userId,
        GetNotificationsQueryDto query,
        CancellationToken ct = default);

    Task<NotificationDto?> GetByIdAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default);

    Task<NotificationDto?> MarkAsReadAsync(
        Guid id,
        Guid userId,
        CancellationToken ct = default);

    Task<int> MarkAllAsReadAsync(
        Guid userId,
        MarkAllNotificationsReadDto dto,
        CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken ct = default);
}
