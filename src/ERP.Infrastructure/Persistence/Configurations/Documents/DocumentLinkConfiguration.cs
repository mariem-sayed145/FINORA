using ERP.Domain.Entities.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Documents;

public class DocumentLinkConfiguration
    : IEntityTypeConfiguration<DocumentLink>
{
    public void Configure(EntityTypeBuilder<DocumentLink> builder)
    {
        builder.ToTable("DocumentLinks", table =>
        {
            table.HasCheckConstraint(
                "CK_DocumentLinks_EntityType_NotEmpty",
                "LEN(LTRIM(RTRIM([EntityType]))) > 0");
        });

        builder.HasKey(dl => dl.Id);

        builder.Property(dl => dl.Id)
            .ValueGeneratedNever();

        builder.Property(dl => dl.DocumentId)
            .IsRequired();

        builder.Property(dl => dl.EntityType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(dl => dl.EntityId)
            .IsRequired();

        builder.Property(dl => dl.CreatedAt)
            .IsRequired();

        builder.Property(dl => dl.CreatedBy)
            .IsRequired(false);

        // Relationship: Document -> DocumentLinks
        builder.HasOne(dl => dl.Document)
            .WithMany(d => d.Links)
            .HasForeignKey(dl => dl.DocumentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(dl => dl.DocumentId);

        builder.HasIndex(dl => new
        {
            dl.EntityType,
            dl.EntityId
        });

        builder.HasIndex(dl => new
            {
                dl.DocumentId,
                dl.EntityType,
                dl.EntityId
            })
            .IsUnique();
    }
}