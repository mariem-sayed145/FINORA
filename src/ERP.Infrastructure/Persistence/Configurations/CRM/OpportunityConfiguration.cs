using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.CRM;

public class OpportunityConfiguration
    : AuditableEntityConfiguration<Opportunity>
{
    public override void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        base.Configure(builder);

        builder.ToTable("Opportunities", table =>
        {
            table.HasCheckConstraint(
                "CK_Opportunities_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");

            table.HasCheckConstraint(
                "CK_Opportunities_ExpectedValue_NonNegative",
                "[ExpectedValue] IS NULL OR [ExpectedValue] >= 0");
        });

        // Properties
        builder.Property(o => o.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(o => o.Stage)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(o => o.ExpectedValue)
            .HasPrecision(19, 4)
            .IsRequired(false);

        builder.Property(o => o.ExpectedCloseDate)
            .HasColumnType("date")
            .IsRequired(false);

        builder.Property(o => o.Description)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(o => o.LostReason)
            .HasMaxLength(1000)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(o => o.Stage);

        builder.HasIndex(o => o.LeadId);

        builder.HasIndex(o => o.ClientId);

        builder.HasIndex(o => o.OwnerId);

        builder.HasIndex(o => o.ExpectedCloseDate);

        // Opportunity -> Lead
        builder.HasOne(o => o.Lead)
            .WithMany(l => l.Opportunities)
            .HasForeignKey(o => o.LeadId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Opportunity -> Client
        builder.HasOne(o => o.Client)
            .WithMany(c => c.Opportunities)
            .HasForeignKey(o => o.ClientId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Opportunity -> Owner (Employee)
        builder.HasOne(o => o.Owner)
            .WithMany()
            .HasForeignKey(o => o.OwnerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        
        // Opportunity -> Service
        builder.HasMany(opportunity => opportunity.ServiceInterests)
            .WithMany(service => service.Opportunities)
            .UsingEntity<Dictionary<string, object>>(
                "OpportunityServiceInterest",
                service => service
                    .HasOne<Service>()
                    .WithMany()
                    .HasForeignKey("ServiceId")
                    .OnDelete(DeleteBehavior.Restrict),
                opportunity => opportunity
                    .HasOne<Opportunity>()
                    .WithMany()
                    .HasForeignKey("OpportunityId")
                    .OnDelete(DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable("OpportunityServiceInterests");
                    join.HasKey("OpportunityId", "ServiceId");
                    join.HasIndex("ServiceId");
                });
    }
}
