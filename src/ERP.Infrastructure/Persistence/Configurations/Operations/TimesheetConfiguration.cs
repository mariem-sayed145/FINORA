using ERP.Domain.Entities.Operations;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Operations;

public class TimesheetConfiguration : AuditableEntityConfiguration<Timesheet>
{
    public override void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        base.Configure(builder);

        builder.ToTable("Timesheets", table =>
        {
            table.HasCheckConstraint(
                "CK_Timesheets_Hours",
                "[Hours] > 0 AND [Hours] <= 24");
        });

        builder.Property(t => t.WorkDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(t => t.Hours)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(t => t.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        // Employee: Required
        builder.HasOne(t => t.Employee)
            .WithMany(e => e.Timesheets)
            .HasForeignKey(t => t.EmployeeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // TaskItem: Required
        builder.HasOne(t => t.TaskItem)
            .WithMany(ti => ti.Timesheets)
            .HasForeignKey(t => t.TaskItemId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(t => t.EmployeeId);

        builder.HasIndex(t => t.TaskItemId);

        builder.HasIndex(t => t.WorkDate);

        builder.HasIndex(t => t.Status);

        builder.HasIndex(t => new
        {
            t.EmployeeId,
            t.WorkDate
        });

        builder.HasIndex(t => new
        {
            t.TaskItemId,
            t.WorkDate
        });
    }
}