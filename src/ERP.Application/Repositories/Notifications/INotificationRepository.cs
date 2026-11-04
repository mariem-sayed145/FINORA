using ERP.Domain.Entities.Notifications;

namespace ERP.Application.Repositories.Notifications;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);
}