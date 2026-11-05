
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Services;

public class ContractConfiguration : AuditableEntityConfiguration<Contract>
{
    public override void Configure(EntityTypeBuilder<Contract> builder)
    {
        base.Configure(builder);

        builder.ToTable("Contracts", table =>
        {
            table.HasCheckConstraint(
                "CK_Contracts_ContractNumber_NotEmpty",
                "LEN(LTRIM(RTRIM([ContractNumber]))) > 0");

            table.HasCheckConstraint(
                "CK_Contracts_Title_NotEmpty",
                "LEN(LTRIM(RTRIM([Title]))) > 0");

            table.HasCheckConstraint(
                "CK_Contracts_Dates",
                "[EndDate] IS NULL OR [EndDate] >= [StartDate]");

            table.HasCheckConstraint(
                "CK_Contracts_ContractValue",
                "[ContractValue] IS NULL OR [ContractValue] >= 0");
        });

        builder.Property(c => c.ContractNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.StartDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(c => c.EndDate)
            .HasColumnType("date")
            .IsRequired(false);

        builder.Property(c => c.ContractValue)
            .HasPrecision(19, 4)
            .IsRequired(false);

        builder.Property(c => c.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired(false);

        builder.Property(c => c.Terms)
            .HasMaxLength(4000)
            .IsRequired(false);

        builder.Property(c => c.TerminationReason)
            .HasMaxLength(1000)
            .IsRequired(false);

        // Client: Required
        builder.HasOne(c => c.Client)
            .WithMany(cl => cl.Contracts)
            .HasForeignKey(c => c.ClientId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Owner: Optional
        builder.HasOne(c => c.Owner)
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(c => c.ContractNumber)
            .IsUnique();

        builder.HasIndex(c => c.ClientId);

        builder.HasIndex(c => c.OwnerId);

        builder.HasIndex(c => c.Status);

        builder.HasIndex(c => new
        {
            c.Status,
            c.StartDate
        });
    }
}
