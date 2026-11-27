using ERP.Domain.Entities.Operations;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Operations;

public class AssignmentConfiguration
    : AuditableEntityConfiguration<Assignment>
{
    public override void Configure(EntityTypeBuilder<Assignment> builder)
    {
        base.Configure(builder);

        builder.ToTable("Assignments", table =>
        {
            table.HasCheckConstraint(
                "CK_Assignments_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");

            table.HasCheckConstraint(
                "CK_Assignments_Dates",
                "[StartDate] IS NULL OR [DueDate] IS NULL OR [DueDate] >= [StartDate]");
        });

        builder.Property(a => a.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(a => a.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(a => a.StartDate)
            .HasColumnType("date")
            .IsRequired(false);

        builder.Property(a => a.DueDate)
            .HasColumnType("date")
            .IsRequired(false);

        // Contract: Required
        builder.HasOne(a => a.Contract)
            .WithMany(c => c.Assignments)
            .HasForeignKey(a => a.ContractId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Contracted service: Optional for compatibility with existing assignments.
        builder.HasOne(a => a.ContractService)
            .WithMany(cs => cs.Assignments)
            .HasForeignKey(a => a.ContractServiceId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Manager: Optional
        builder.HasOne(a => a.Manager)
            .WithMany()
            .HasForeignKey(a => a.ManagerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(a => a.ContractId);
        builder.HasIndex(a => a.ContractServiceId);

        builder.HasIndex(a => a.ManagerId);

        builder.HasIndex(a => a.Status);

        builder.HasIndex(a => new
        {
            a.Status,
            a.DueDate
        });
    }
}
