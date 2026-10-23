using ERP.Domain.Entities.Accounting;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Accounting;

public class AccountConfiguration : AuditableEntityConfiguration<Account>
{
    public override void Configure(EntityTypeBuilder<Account> builder)
    {
        base.Configure(builder);

        builder.ToTable("Accounts", table =>
        {
            table.HasCheckConstraint(
                "CK_Accounts_Code_NotEmpty",
                "LEN(LTRIM(RTRIM([Code]))) > 0");

            table.HasCheckConstraint(
                "CK_Accounts_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        // Properties
        builder.Property(a => a.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(a => a.AccountType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(a => a.Description)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(a => a.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Indexes
        builder.HasIndex(a => a.Code)
            .IsUnique();

        builder.HasIndex(a => a.Name);

        builder.HasIndex(a => a.ParentAccountId);

        // Self-referencing relationship
        builder.HasOne(a => a.ParentAccount)
            .WithMany(a => a.ChildAccounts)
            .HasForeignKey(a => a.ParentAccountId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Account -> Journal Entry Lines
        builder.HasMany(a => a.JournalEntryLines)
            .WithOne(line => line.Account)
            .HasForeignKey(line => line.AccountId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
