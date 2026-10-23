using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Organization;

public class EmployeeConfiguration : AuditableEntityConfiguration<Employee>
{
    public override void Configure(EntityTypeBuilder<Employee> builder)
    {
        base.Configure(builder);

        builder.ToTable("Employees", table =>
        {
            table.HasCheckConstraint(
                "CK_Employees_EmployeeNumber_NotEmpty",
                "LEN(LTRIM(RTRIM([EmployeeNumber]))) > 0");

            table.HasCheckConstraint(
                "CK_Employees_FirstName_NotEmpty",
                "LEN(LTRIM(RTRIM([FirstName]))) > 0");

            table.HasCheckConstraint(
                "CK_Employees_LastName_NotEmpty",
                "LEN(LTRIM(RTRIM([LastName]))) > 0");
        });

        // Properties
        builder.Property(e => e.EmployeeNumber)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(e => e.FirstName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.LastName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.PhoneNumber)
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(e => e.JobTitle)
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(e => e.HireDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(e => e.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Soft Delete
        SoftDeletableConfiguration.Configure(builder);

        // Indexes
        builder.HasIndex(e => e.EmployeeNumber)
            .IsUnique();

        builder.HasIndex(e => e.Email)
            .IsUnique();

        builder.HasIndex(e => e.DepartmentId);

        builder.HasIndex(e => e.ManagerId);

        // Relationship: Employee -> Department
        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Self-referencing relationship: Manager -> Direct Reports
        builder.HasOne(e => e.Manager)
            .WithMany(e => e.DirectReports)
            .HasForeignKey(e => e.ManagerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
