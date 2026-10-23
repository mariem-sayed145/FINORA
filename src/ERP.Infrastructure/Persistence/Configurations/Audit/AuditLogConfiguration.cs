using ERP.Domain.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Audit;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        // Primary Key
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // Properties
        builder.Property(x => x.ActorId)
            .IsRequired(false);

        builder.Property(x => x.Action)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.EntityType)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.EntityId)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.OldValues)
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(x => x.NewValues)
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(x => x.OccurredAt)
            .IsRequired();

        builder.Property(x => x.CorrelationId)
            .HasMaxLength(100)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(x => x.ActorId);

        builder.HasIndex(x => x.OccurredAt);

        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId
        });

        builder.HasIndex(x => x.CorrelationId);
    }
}