using ERP.Domain.Entities.Services;
using ERP.Domain.Enums;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Services;

public class ContractServiceConfiguration : AuditableEntityConfiguration<ContractService>
{
    public override void Configure(
        EntityTypeBuilder<ContractService> builder)
    {
        base.Configure(builder);

        builder.ToTable("ContractServices", table =>
        {
            table.HasCheckConstraint(
                "CK_ContractServices_AgreedPrice",
                "[AgreedPrice] IS NULL OR [AgreedPrice] >= 0");
        });

        builder.Property(cs => cs.AgreedPrice)
            .HasPrecision(19, 4)
            .IsRequired(false);

        builder.Property(cs => cs.BillingBasis)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(cs => cs.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(cs => cs.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(ContractedServiceStatus.Pending)
            .IsRequired();

        // Contract: Required
        builder.HasOne(cs => cs.Contract)
            .WithMany(c => c.ContractServices)
            .HasForeignKey(cs => cs.ContractId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Service: Required
        builder.HasOne(cs => cs.Service)
            .WithMany(s => s.ContractServices)
            .HasForeignKey(cs => cs.ServiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(cs => cs.ContractId);

        builder.HasIndex(cs => cs.ServiceId);

        // Prevent adding the same service twice to one contract
        builder.HasIndex(cs => new
            {
                cs.ContractId,
                cs.ServiceId
            })
            .IsUnique();
    }
}
