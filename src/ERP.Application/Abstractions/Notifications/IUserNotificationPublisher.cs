using ERP.Application.DTOs.Notifications;

namespace ERP.Application.Abstractions.Notifications;

/// <summary>Publishes a persisted user notification to active realtime connections.</summary>
public interface IUserNotificationPublisher
{
    /// <summary>Sends one notification to the authenticated user's private channel.</summary>
    Task PublishAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default);
}
