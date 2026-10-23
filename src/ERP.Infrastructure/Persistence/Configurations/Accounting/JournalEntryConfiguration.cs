using ERP.Domain.Entities.Accounting;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Accounting;

public class JournalEntryConfiguration : AuditableEntityConfiguration<JournalEntry>
{
    public override void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        base.Configure(builder);

        builder.ToTable("JournalEntries", table =>
        {
            table.HasCheckConstraint(
                "CK_JournalEntries_EntryNumber_NotEmpty",
                "LEN(LTRIM(RTRIM([EntryNumber]))) > 0");
        });

        // Properties
        builder.Property(j => j.EntryNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(j => j.EntryDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(j => j.Status)
            .HasMaxLength(30)
            .HasDefaultValue("Draft")
            .IsRequired();

        builder.Property(j => j.SourceType)
            .HasMaxLength(50)
            .HasDefaultValue("Manual")
            .IsRequired();

        builder.Property(j => j.Description)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(j => j.Reference)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(j => j.ManualEntryReason)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(j => j.PostedAt)
            .IsRequired(false);

        builder.Property(j => j.PostedBy)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(j => j.EntryNumber)
            .IsUnique();

        builder.HasIndex(j => j.EntryDate);

        builder.HasIndex(j => j.Status);

        builder.HasIndex(j => new { j.SourceType, j.SourceId });

        builder.HasIndex(j => j.ReversalOfJournalEntryId);

        // Self-referencing reversal relationship
        builder.HasOne(j => j.ReversalOfJournalEntry)
            .WithMany(j => j.Reversals)
            .HasForeignKey(j => j.ReversalOfJournalEntryId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Journal Entry -> Lines
        builder.HasMany(j => j.Lines)
            .WithOne(line => line.JournalEntry)
            .HasForeignKey(line => line.JournalEntryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
