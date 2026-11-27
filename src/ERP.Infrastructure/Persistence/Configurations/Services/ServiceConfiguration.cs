using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Services;

public class ServiceConfiguration : AuditableEntityConfiguration<Service>
{
    public override void Configure(EntityTypeBuilder<Service> builder)
    {
        base.Configure(builder);

        builder.ToTable("Services", table =>
        {
            table.HasCheckConstraint(
                "CK_Services_Code_NotEmpty",
                "LEN(LTRIM(RTRIM([Code]))) > 0");

            table.HasCheckConstraint(
                "CK_Services_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        builder.Property(s => s.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(s => s.Category)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(s => s.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Soft Delete
        SoftDeletableConfiguration.Configure(builder);

        // Indexes
        builder.HasIndex(s => s.Code)
            .IsUnique();

        builder.HasIndex(s => s.Name)
            .IsUnique();

        builder.HasIndex(s => s.Category);

        builder.HasIndex(s => s.IsActive);
    }
}