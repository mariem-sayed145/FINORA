using ERP.Domain.Entities.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Billing;

public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines", table =>
        {
            table.HasCheckConstraint(
                "CK_InvoiceLines_Quantity_Positive",
                "[Quantity] > 0");

            table.HasCheckConstraint(
                "CK_InvoiceLines_Amounts_NonNegative",
                "[UnitPrice] >= 0 AND [TaxAmount] >= 0 " +
                "AND [DiscountAmount] >= 0 AND [LineTotal] >= 0");
        });

        // Primary Key
        builder.HasKey(line => line.Id);

        builder.Property(line => line.Id)
            .ValueGeneratedNever();

        // Properties
        builder.Property(line => line.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(line => line.Quantity)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.UnitPrice)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.TaxAmount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.DiscountAmount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.LineTotal)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.SourceType)
            .HasMaxLength(50)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(line => line.InvoiceId);

        builder.HasIndex(line => line.ContractServiceId);

        builder.HasIndex(line => new
        {
            line.SourceType,
            line.SourceId
        });

        // Invoice relationship
        builder.HasOne(line => line.Invoice)
            .WithMany(invoice => invoice.Lines)
            .HasForeignKey(line => line.InvoiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Contract Service relationship
        builder.HasOne(line => line.ContractService)
            .WithMany()
            .HasForeignKey(line => line.ContractServiceId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
