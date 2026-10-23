using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.CRM;

public class CrmActivityConfiguration
    : AuditableEntityConfiguration<CrmActivity>
{
    public override void Configure(EntityTypeBuilder<CrmActivity> builder)
    {
        base.Configure(builder);

        builder.ToTable("CrmActivities", table =>
        {
            table.HasCheckConstraint(
                "CK_CrmActivities_ActivityType_NotEmpty",
                "LEN(LTRIM(RTRIM([ActivityType]))) > 0");

            table.HasCheckConstraint(
                "CK_CrmActivities_Subject_NotEmpty",
                "LEN(LTRIM(RTRIM([Subject]))) > 0");
        });

        // Properties
        builder.Property(a => a.ActivityType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(a => a.Subject)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(a => a.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(a => a.ActivityDate)
            .IsRequired();

        builder.Property(a => a.DueDate)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(a => a.ActivityDate);

        builder.HasIndex(a => a.LeadId);

        builder.HasIndex(a => a.OpportunityId);

        builder.HasIndex(a => a.ClientId);

        builder.HasIndex(a => a.EmployeeId);

        // Activity -> Lead
        builder.HasOne(a => a.Lead)
            .WithMany()
            .HasForeignKey(a => a.LeadId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Activity -> Opportunity
        builder.HasOne(a => a.Opportunity)
            .WithMany()
            .HasForeignKey(a => a.OpportunityId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Activity -> Client
        builder.HasOne(a => a.Client)
            .WithMany()
            .HasForeignKey(a => a.ClientId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Activity -> Employee
        // EmployeeId exists, but the entity has no Employee navigation property.
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
