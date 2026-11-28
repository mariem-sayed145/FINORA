
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Billing;

public class InvoiceConfiguration : AuditableEntityConfiguration<Invoice>
{
    public override void Configure(EntityTypeBuilder<Invoice> builder)
    {
        base.Configure(builder);

        builder.ToTable("Invoices", table =>
        {
            table.HasCheckConstraint(
                "CK_Invoices_Amounts_NonNegative",
                "[Subtotal] >= 0 AND [TaxAmount] >= 0 " +
                "AND [DiscountAmount] >= 0 AND [TotalAmount] >= 0");

            table.HasCheckConstraint(
                "CK_Invoices_DueDate",
                "[DueDate] >= [IssueDate]");
        });

        // Properties
        builder.Property(i => i.InvoiceNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(i => i.IssueDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(i => i.DueDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(i => i.Subtotal)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(i => i.TaxAmount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(i => i.DiscountAmount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(i => i.TotalAmount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(i => i.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired(false);

        builder.Property(i => i.Notes)
            .HasMaxLength(2000)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(i => i.InvoiceNumber)
            .IsUnique();

        builder.HasIndex(i => i.ClientId);

        builder.HasIndex(i => i.ContractId);

        builder.HasIndex(i => i.ContractedServiceId);

        builder.HasIndex(i => i.AssignmentId);

        builder.HasIndex(i => i.Status);

        builder.HasIndex(i => new
        {
            i.ClientId,
            i.IssueDate
        });

        // Client relationship
        builder.HasOne(i => i.Client)
            .WithMany()
            .HasForeignKey(i => i.ClientId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Contract relationship
        builder.HasOne(i => i.Contract)
            .WithMany()
            .HasForeignKey(i => i.ContractId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Contracted service relationship (optional traceability link)
        builder.HasOne(i => i.ContractedService)
            .WithMany()
            .HasForeignKey(i => i.ContractedServiceId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Assignment relationship (optional traceability link)
        builder.HasOne(i => i.Assignment)
            .WithMany()
            .HasForeignKey(i => i.AssignmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Invoice -> Lines
        builder.HasMany(i => i.Lines)
            .WithOne(line => line.Invoice)
            .HasForeignKey(line => line.InvoiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Invoice -> Payments
        builder.HasMany(i => i.Payments)
            .WithOne(payment => payment.Invoice)
            .HasForeignKey(payment => payment.InvoiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
