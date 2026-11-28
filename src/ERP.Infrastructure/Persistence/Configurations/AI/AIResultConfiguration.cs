using ERP.Domain.Entities.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.AI;

public class AIResultConfiguration : IEntityTypeConfiguration<AIResult>
{
    public void Configure(EntityTypeBuilder<AIResult> builder)
    {
        builder.ToTable("AIResults");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.AIRequestId).IsRequired();
        builder.Property(x => x.ResultJson).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.ExpiresAt).IsRequired(false);

        // One request produces at most one result (R38, 1:0..1).
        builder.HasIndex(x => x.AIRequestId).IsUnique();
        builder.HasIndex(x => x.ExpiresAt);

        builder.HasOne<AIRequest>()
            .WithOne()
            .HasForeignKey<AIResult>(x => x.AIRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
