using ERP.Application.Common.Models;
using ERP.Application.DTOs.Notifications;

namespace ERP.Application.Services.Interfaces.Notifications;

public interface INotificationServices
{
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