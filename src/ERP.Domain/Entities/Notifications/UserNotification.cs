using ERP.Domain.Common;

namespace ERP.Domain.Entities.Notifications;

public class UserNotification : Entity
{
    public Guid NotificationId { get; set; }
    public Notification Notification { get; set; } = null!;
    
    public Guid UserId { get; set; }

    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}