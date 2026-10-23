using ERP.Domain.Entities.Expenses;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Expenses;

public class ExpenseConfiguration : AuditableEntityConfiguration<Expense>
{
    public override void Configure(EntityTypeBuilder<Expense> builder)
    {
        base.Configure(builder);

        builder.ToTable("Expenses", table =>
        {
            table.HasCheckConstraint(
                "CK_Expenses_Amount",
                "[Amount] > 0");

            table.HasCheckConstraint(
                "CK_Expenses_ReferenceNumber_NotEmpty",
                "LEN(LTRIM(RTRIM([ReferenceNumber]))) > 0");

            table.HasCheckConstraint(
                "CK_Expenses_Description_NotEmpty",
                "LEN(LTRIM(RTRIM([Description]))) > 0");
        });

        builder.Property(e => e.ReferenceNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(e => e.Amount)
            .HasPrecision(19, 4)
            .IsRequired();

        builder.Property(e => e.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired(false);

        builder.Property(e => e.ExpenseDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(e => e.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(e => e.ReceiptStorageKey)
            .HasMaxLength(500)
            .IsRequired(false);

        builder.Property(e => e.Notes)
            .HasMaxLength(2000)
            .IsRequired(false);

        // ExpenseCategory: Required relationship
        builder.HasOne(e => e.ExpenseCategory)
            .WithMany(c => c.Expenses)
            .HasForeignKey(e => e.ExpenseCategoryId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Employee: Optional relationship
        builder.HasOne(e => e.Employee)
            .WithMany()
            .HasForeignKey(e => e.EmployeeId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Contract: Optional relationship
        builder.HasOne(e => e.Contract)
            .WithMany()
            .HasForeignKey(e => e.ContractId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Assignment: Optional relationship
        builder.HasOne(e => e.Assignment)
            .WithMany()
            .HasForeignKey(e => e.AssignmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(e => e.ReferenceNumber)
            .IsUnique();

        builder.HasIndex(e => e.ExpenseDate);

        builder.HasIndex(e => e.Status);

        builder.HasIndex(e => e.ExpenseCategoryId);

        builder.HasIndex(e => e.EmployeeId);

        builder.HasIndex(e => e.ContractId);

        builder.HasIndex(e => e.AssignmentId);

        builder.HasIndex(e => new
        {
            e.Status,
            e.ExpenseDate
        });
    }
}
