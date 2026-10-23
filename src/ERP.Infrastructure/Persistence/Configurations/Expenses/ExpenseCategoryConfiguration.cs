using ERP.Domain.Entities.Expenses;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Expenses;

public class ExpenseCategoryConfiguration : AuditableEntityConfiguration<ExpenseCategory>
{
    public override void Configure(
        EntityTypeBuilder<ExpenseCategory> builder)
    {
        base.Configure(builder);

        builder.ToTable("ExpenseCategories", table =>
        {
            table.HasCheckConstraint(
                "CK_ExpenseCategories_Code_NotEmpty",
                "LEN(LTRIM(RTRIM([Code]))) > 0");

            table.HasCheckConstraint(
                "CK_ExpenseCategories_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        builder.Property(c => c.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(c => c.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(c => c.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Soft Delete
        SoftDeletableConfiguration.Configure(builder);

        // Indexes
        builder.HasIndex(c => c.Code)
            .IsUnique();

        builder.HasIndex(c => c.Name);

        builder.HasIndex(c => c.IsActive);
    }
}