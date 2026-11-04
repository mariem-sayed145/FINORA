using ERP.Application.Common.Models;
using ERP.Domain.Entities.Notifications;

namespace ERP.Application.Repositories.Notifications;

public interface IUserNotificationRepository
{
    Task<PaginatedList<UserNotification>> GetPagedForUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        bool? isRead,
        string? type,
        DateTime? createdFrom,
        DateTime? createdTo,
        string? sortBy,
        bool descending,
        CancellationToken ct = default);

    Task<UserNotification?> GetForUserAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken ct = default);

    Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTime? before,
        CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}