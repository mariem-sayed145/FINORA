using ERP.Application.Repositories.Notifications;
using ERP.Domain.Entities.Notifications;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Notifications;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly FinoraDbContext _context;

    public NotificationRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public Task<Notification?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == id, ct);
    }
}