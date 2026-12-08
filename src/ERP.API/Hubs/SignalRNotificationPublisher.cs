using ERP.Application.Abstractions.Notifications;
using ERP.Application.DTOs.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace ERP.API.Hubs;

/// <summary>Delivers persisted notifications to the recipient's authenticated SignalR group.</summary>
public sealed class SignalRNotificationPublisher(IHubContext<NotificationsHub> hub) : IUserNotificationPublisher
{
    /// <inheritdoc />
    public Task PublishAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default) =>
        hub.Clients.Group($"user:{userId:D}")
            .SendAsync("NotificationReceived", notification, cancellationToken);
}
