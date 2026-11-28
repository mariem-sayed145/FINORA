using ERP.Domain.Entities.BackgroundProcessing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.BackgroundProcessing;

public class BackgroundJobConfiguration : IEntityTypeConfiguration<BackgroundJob>
{
    public void Configure(EntityTypeBuilder<BackgroundJob> builder)
    {
        builder.ToTable("BackgroundJobs", table =>
        {
            table.HasCheckConstraint(
                "CK_BackgroundJobs_RetryCount_NonNegative",
                "[RetryCount] >= 0");
        });

        // Primary Key
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // Properties
        builder.Property(x => x.RequestedByUserId)
            .IsRequired(false);

        builder.Property(x => x.CorrelationId)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.JobType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasMaxLength(30)
            .HasDefaultValue("Pending")
            .IsRequired();

        builder.Property(x => x.Payload)
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(x => x.RetryCount)
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.StartedAt)
            .IsRequired(false);

        builder.Property(x => x.CompletedAt)
            .IsRequired(false);

        builder.Property(x => x.NextAttemptAt)
            .IsRequired(false);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(4000)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => new
        {
            x.Status,
            x.NextAttemptAt
        });

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => new
        {
            x.JobType,
            x.Status
        });

        // Jobs are always queried by requester (API §28 scope: self).
        builder.HasIndex(x => new
        {
            x.RequestedByUserId,
            x.CreatedAt
        });

        builder.HasIndex(x => x.CorrelationId);
    }
}