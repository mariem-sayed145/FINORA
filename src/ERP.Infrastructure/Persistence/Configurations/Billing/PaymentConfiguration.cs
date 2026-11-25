
using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Billing;

public class PaymentConfiguration : AuditableEntityConfiguration<Payment>
{
    public override void Configure(EntityTypeBuilder<Payment> builder)
    {
        base.Configure(builder);

        builder.ToTable("Payments", table =>
        {
            table.HasCheckConstraint(
                "CK_Payments_Amount_Positive",
                "[Amount] > 0");
        });

        // Properties
        builder.Property(p => p.PaymentReference)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.Amount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(p => p.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired(false);

        builder.Property(p => p.PaymentDate)
            .IsRequired();

        builder.Property(p => p.Method)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.ExternalReference)
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(p => p.PaymentReference)
            .IsUnique();

        builder.HasIndex(p => p.InvoiceId);

        builder.HasIndex(p => p.Status);

        builder.HasIndex(p => p.PaymentDate);

        builder.HasIndex(p => p.ExternalReference);

        builder.HasIndex(p => p.ReversalOfPaymentId);

        // Invoice relationship
        builder.HasOne(p => p.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Reversal self-reference (SRS-PAY-003): the reversal points at the
        // original payment, which is never deleted.
        builder.HasOne(p => p.ReversalOfPayment)
            .WithMany(p => p.Reversals)
            .HasForeignKey(p => p.ReversalOfPaymentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
