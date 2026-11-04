using ERP.Domain.Entities.Documents;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Documents;

public class DocumentConfiguration : AuditableEntityConfiguration<Document>
{
    public override void Configure(EntityTypeBuilder<Document> builder)
    {
        base.Configure(builder);

        builder.ToTable("Documents", table =>
        {
            table.HasCheckConstraint(
                "CK_Documents_FileSizeBytes",
                "[FileSizeBytes] >= 0");

            table.HasCheckConstraint(
                "CK_Documents_FileName_NotEmpty",
                "LEN(LTRIM(RTRIM([FileName]))) > 0");

            table.HasCheckConstraint(
                "CK_Documents_StorageKey_NotEmpty",
                "LEN(LTRIM(RTRIM([StorageKey]))) > 0");
        });

        builder.Property(d => d.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(d => d.ContentType)
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(d => d.FileSizeBytes)
            .IsRequired();

        builder.Property(d => d.StorageKey)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(d => d.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(x => x.Category)
            .HasMaxLength(100)
            .IsRequired();

        // Soft Delete
        SoftDeletableConfiguration.Configure(builder);

        // Indexes
        builder.HasIndex(d => d.StorageKey)
            .IsUnique();

        builder.HasIndex(d => d.FileName);

        builder.HasIndex(d => d.CreatedAt);
    }
}