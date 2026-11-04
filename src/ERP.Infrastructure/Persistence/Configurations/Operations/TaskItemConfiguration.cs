using ERP.Domain.Entities.Operations;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Operations;

public class TaskItemConfiguration
    : AuditableEntityConfiguration<TaskItem>
{
    public override void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        base.Configure(builder);

        builder.ToTable("TaskItems", table =>
        {
            table.HasCheckConstraint(
                "CK_TaskItems_Title_NotEmpty",
                "LEN(LTRIM(RTRIM([Title]))) > 0");

            table.HasCheckConstraint(
                "CK_TaskItems_CompletedAt",
                "[CompletedAt] IS NULL OR [Status] = 'Completed'");
        });

        builder.Property(t => t.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.Priority)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(t => t.DueAt)
            .IsRequired(false);

        builder.Property(t => t.CompletedAt)
            .IsRequired(false);

        // Assignment: Required
        builder.HasOne(t => t.Assignment)
            .WithMany(a => a.Tasks)
            .HasForeignKey(t => t.AssignmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Assignee: Optional
        builder.HasOne(t => t.Assignee)
            .WithMany(e => e.AssignedTasks)
            .HasForeignKey(t => t.AssigneeId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes
        builder.HasIndex(t => t.AssignmentId);

        builder.HasIndex(t => t.AssigneeId);

        builder.HasIndex(t => t.Status);

        builder.HasIndex(t => t.Priority);

        builder.HasIndex(t => t.DueAt);

        builder.HasIndex(t => new
        {
            t.AssigneeId,
            t.Status,
            t.DueAt
        });
    }
}
