using ERP.Domain.Entities.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Accounting;

public class JournalEntryLineConfiguration : IEntityTypeConfiguration<JournalEntryLine>
{
    public void Configure(EntityTypeBuilder<JournalEntryLine> builder)
    {
        builder.ToTable("JournalEntryLines", table =>
        {
            table.HasCheckConstraint(
                "CK_JournalEntryLines_NonNegativeAmounts",
                "[Debit] >= 0 AND [Credit] >= 0");

            table.HasCheckConstraint(
                "CK_JournalEntryLines_DebitOrCredit",
                "([Debit] > 0 AND [Credit] = 0) OR " +
                "([Credit] > 0 AND [Debit] = 0)");
        });

        // Primary Key
        builder.HasKey(line => line.Id);

        builder.Property(line => line.Id)
            .ValueGeneratedNever();

        // Properties
        builder.Property(line => line.Description)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(line => line.LineNumber)
            .IsRequired();

        builder.Property(line => line.Debit)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(line => line.Credit)
            .HasPrecision(19, 4)
            .IsRequired();

        // Indexes
        builder.HasIndex(line => line.JournalEntryId);

        builder.HasIndex(line => new { line.JournalEntryId, line.LineNumber });

        builder.HasIndex(line => line.AccountId);

        // Journal Entry relationship
        builder.HasOne(line => line.JournalEntry)
            .WithMany(entry => entry.Lines)
            .HasForeignKey(line => line.JournalEntryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Account relationship
        builder.HasOne(line => line.Account)
            .WithMany(account => account.JournalEntryLines)
            .HasForeignKey(line => line.AccountId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}