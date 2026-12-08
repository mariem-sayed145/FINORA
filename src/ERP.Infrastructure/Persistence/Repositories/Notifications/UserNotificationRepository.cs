using ERP.Application.Common.Models;
using ERP.Application.Repositories.Notifications;
using ERP.Domain.Entities.Notifications;
using ERP.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Repositories.Notifications;

public sealed class UserNotificationRepository : IUserNotificationRepository
{
    private readonly FinoraDbContext _context;

    public UserNotificationRepository(FinoraDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(Notification notification, IReadOnlyCollection<Guid> userIds, CancellationToken ct = default)
    {
        var now = notification.CreatedAt;
        notification.UserNotifications = userIds.Distinct().Select(userId => new UserNotification
        {
            Id = Guid.NewGuid(),
            NotificationId = notification.Id,
            UserId = userId,
            IsRead = false,
            CreatedAt = now
        }).ToList();

        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<PaginatedList<UserNotification>> GetPagedForUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        bool? isRead,
        string? type,
        DateTime? createdFrom,
        DateTime? createdTo,
        string? sortBy,
        bool descending,
        CancellationToken ct = default)
    {
        var query = _context.UserNotifications
            .AsNoTracking()
            .Include(un => un.Notification)
            .Where(un => un.UserId == userId);

        if (isRead.HasValue)
            query = query.Where(un => un.IsRead == isRead.Value);

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(un => un.Notification.Type == type);

        if (createdFrom.HasValue)
            query = query.Where(un =>
                un.CreatedAt >= createdFrom.Value);

        if (createdTo.HasValue)
            query = query.Where(un =>
                un.CreatedAt <= createdTo.Value);

        query = (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("createdat", false) =>
                query.OrderBy(un => un.CreatedAt).ThenBy(un => un.Id),

            ("createdat", true) =>
                query.OrderByDescending(un => un.CreatedAt)
                    .ThenByDescending(un => un.Id),

            _ =>
                query.OrderByDescending(un => un.CreatedAt)
                    .ThenByDescending(un => un.Id)
        };

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedList<UserNotification>(
            items,
            totalCount,
            pageNumber,
            pageSize);
    }

    public Task<UserNotification?> GetForUserAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken ct = default)
    {
        return _context.UserNotifications
            .Include(un => un.Notification)
            .FirstOrDefaultAsync(
                un => un.NotificationId == notificationId &&
                      un.UserId == userId,
                ct);
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTime? before,
        CancellationToken ct = default)
    {
        var query = _context.UserNotifications
            .Where(un =>
                un.UserId == userId &&
                !un.IsRead);

        if (before.HasValue)
            query = query.Where(un => un.CreatedAt <= before.Value);

        var notifications = await query.ToListAsync(ct);

        var now = DateTime.UtcNow;

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
        }

        return notifications.Count;
    }

    public Task<int> GetUnreadCountAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        return _context.UserNotifications
            .CountAsync(
                un => un.UserId == userId && !un.IsRead,
                ct);
    }

    public async Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        await _context.SaveChangesAsync(ct);
    }
}
