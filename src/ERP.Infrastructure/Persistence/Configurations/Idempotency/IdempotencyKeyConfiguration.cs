using ERP.Domain.Entities.Idempotency;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Idempotency;

public class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.ToTable("IdempotencyKeys");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Key).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Scope).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Operation).HasMaxLength(200).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.StatusCode).IsRequired();
        builder.Property(x => x.ResponseBody).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        // The same key may be used once per user and command. The database enforces it, so two requests that
        // arrive at the same moment cannot both be processed.
        builder.HasIndex(x => new { x.Scope, x.Operation, x.Key }).IsUnique();

        // Lets old keys be cleaned up by age (the retention period is still to be decided).
        builder.HasIndex(x => x.CreatedAt);
    }
}
