using ERP.Domain.Entities.Organization;
using ERP.Infrastructure.Persistence.Configurations.Base;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations.Organization;

public class DepartmentConfiguration : AuditableEntityConfiguration<Department>
{
    public override void Configure(EntityTypeBuilder<Department> builder)
    {
        base.Configure(builder);

        builder.ToTable("Departments", table =>
        {
            table.HasCheckConstraint(
                "CK_Departments_Code_NotEmpty",
                "LEN(LTRIM(RTRIM([Code]))) > 0");

            table.HasCheckConstraint(
                "CK_Departments_Name_NotEmpty",
                "LEN(LTRIM(RTRIM([Name]))) > 0");
        });

        // Properties
        builder.Property(d => d.Code)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(d => d.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(d => d.Description)
            .HasMaxLength(1000)
            .IsRequired(false);

        builder.Property(d => d.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        // Indexes
        builder.HasIndex(d => d.Code)
            .IsUnique();

        builder.HasIndex(d => d.Name);

        // Self-referencing relationship: Parent Department
        builder.HasOne(d => d.ParentDepartment)
            .WithMany(d => d.SubDepartments)
            .HasForeignKey(d => d.ParentDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relationship: Department -> Employees
        builder.HasMany(d => d.Employees)
            .WithOne(e => e.Department)
            .HasForeignKey(e => e.DepartmentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}