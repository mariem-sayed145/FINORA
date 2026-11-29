using ERP.Domain.Entities.Billing;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Billing;

/// <summary>
/// EF Core mapping for <see cref="CreditNote"/>.
/// </summary>
public class CreditNoteConfiguration : AuditableEntityConfiguration<CreditNote>
{
    public override void Configure(EntityTypeBuilder<CreditNote> builder)
    {
        base.Configure(builder);

        builder.ToTable("CreditNotes", table =>
        {
            table.HasCheckConstraint(
                "CK_CreditNotes_Amount_Positive",
                "[Amount] > 0");
        });

        builder.Property(c => c.Reference)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.Amount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(c => c.Reason)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(c => c.CreditDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(c => c.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired(false);

        builder.HasIndex(c => c.Reference)
            .IsUnique();

        builder.HasIndex(c => c.InvoiceId);

        builder.HasIndex(c => c.CreditDate);

        builder.HasOne(c => c.Invoice)
            .WithMany(i => i.CreditNotes)
            .HasForeignKey(c => c.InvoiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
