using ERP.Domain.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Notifications;

public class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint(
                "CK_Notifications_Type_NotEmpty",
                "LEN(LTRIM(RTRIM([Type]))) > 0");

            table.HasCheckConstraint(
                "CK_Notifications_Title_NotEmpty",
                "LEN(LTRIM(RTRIM([Title]))) > 0");

            table.HasCheckConstraint(
                "CK_Notifications_Message_NotEmpty",
                "LEN(LTRIM(RTRIM([Message]))) > 0");
        });

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id)
            .ValueGeneratedNever();

        builder.Property(n => n.Type)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(n => n.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.Message)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(n => n.RelatedEntityType)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(n => n.RelatedEntityId)
            .IsRequired(false);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        // Notification -> UserNotifications
        builder.HasMany(n => n.UserNotifications)
            .WithOne(un => un.Notification)
            .HasForeignKey(un => un.NotificationId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(n => n.CreatedAt);

        builder.HasIndex(n => n.Type);

        builder.HasIndex(n => new
        {
            n.RelatedEntityType,
            n.RelatedEntityId
        });
    }
}
