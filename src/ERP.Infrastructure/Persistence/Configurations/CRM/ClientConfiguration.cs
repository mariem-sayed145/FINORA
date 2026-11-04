
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.CRM;

public class ClientConfiguration : AuditableEntityConfiguration<Client>
{
    public override void Configure(EntityTypeBuilder<Client> builder)
    {
        base.Configure(builder);

        builder.ToTable("Clients", table =>
        {
            table.HasCheckConstraint(
                "CK_Clients_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        // Properties
        builder.Property(c => c.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.LegalName)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(c => c.TaxNumber)
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(c => c.Email)
            .HasMaxLength(256)
            .IsRequired(false);

        builder.Property(c => c.PhoneNumber)
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(c => c.Address)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(c => c.Industry)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(c => c.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(c => c.OriginOpportunityId)
            .IsRequired(false);

        builder.Property(c => c.OwnerId)
            .IsRequired(false);

        // Soft Delete
        SoftDeletableConfiguration.Configure(builder);

        // Indexes
        builder.HasIndex(c => c.Name);

        builder.HasIndex(c => c.TaxNumber);

        builder.HasIndex(c => c.Email);

        builder.HasIndex(c => c.OriginOpportunityId)
            .IsUnique()
            .HasFilter("[OriginOpportunityId] IS NOT NULL");

        builder.HasIndex(c => c.OwnerId);

        // Client -> Contracts
        builder.HasMany(c => c.Contracts)
            .WithOne(c => c.Client)
            .HasForeignKey(c => c.ClientId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Client -> Opportunities
        builder.HasMany(c => c.Opportunities)
            .WithOne(o => o.Client)
            .HasForeignKey(o => o.ClientId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // Client -> Origin Opportunity
        builder.HasOne<Opportunity>()
            .WithMany()
            .HasForeignKey(c => c.OriginOpportunityId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Owner)
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
