using ERP.Domain.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Notifications;

public class UserNotificationConfiguration
    : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.ToTable("UserNotifications", table =>
        {
            table.HasCheckConstraint(
                "CK_UserNotifications_ReadState",
                "([IsRead] = 0 AND [ReadAt] IS NULL) OR " +
                "([IsRead] = 1 AND [ReadAt] IS NOT NULL)");
        });

        builder.HasKey(un => un.Id);

        builder.Property(un => un.Id)
            .ValueGeneratedNever();

        builder.Property(un => un.NotificationId)
            .IsRequired();

        builder.Property(un => un.UserId)
            .IsRequired();

        builder.Property(un => un.IsRead)
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(un => un.ReadAt)
            .IsRequired(false);

        builder.Property(un => un.CreatedAt)
            .IsRequired();

        // Notification -> UserNotifications
        builder.HasOne(un => un.Notification)
            .WithMany(n => n.UserNotifications)
            .HasForeignKey(un => un.NotificationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Prevent duplicate assignment of the same notification to a user
        builder.HasIndex(un => new
            {
                un.NotificationId,
                un.UserId
            })
            .IsUnique();

        // Useful for retrieving a user's notifications
        builder.HasIndex(un => new
        {
            un.UserId,
            un.IsRead,
            un.CreatedAt
        });

        builder.HasIndex(un => un.NotificationId);
    }
}