using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.CRM;

public class LeadConfiguration
    : AuditableEntityConfiguration<Lead>
{
    public override void Configure(EntityTypeBuilder<Lead> builder)
    {
        base.Configure(builder);

        builder.ToTable("Leads", table =>
        {
            table.HasCheckConstraint(
                "CK_Leads_FirstName_NotEmpty",
                "LEN(LTRIM(RTRIM([FirstName]))) > 0");

            table.HasCheckConstraint(
                "CK_Leads_LastName_NotEmpty",
                "LEN(LTRIM(RTRIM([LastName]))) > 0");
        });

        // Properties
        builder.Property(l => l.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(l => l.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(l => l.CompanyName)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(l => l.Email)
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(l => l.PhoneNumber)
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(l => l.Source)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(l => l.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(l => l.Notes)
            .HasMaxLength(2000)
            .IsRequired(false);

        // Indexes
        builder.HasIndex(l => l.Status);

        builder.HasIndex(l => l.OwnerId);

        builder.HasIndex(l => l.Email);

        // Lead -> Opportunities
        builder.HasMany(l => l.Opportunities)
            .WithOne(o => o.Lead)
            .HasForeignKey(o => o.LeadId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Lead -> Owner (Employee)
        builder.HasOne(l => l.Owner)
            .WithMany()
            .HasForeignKey(l => l.OwnerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
