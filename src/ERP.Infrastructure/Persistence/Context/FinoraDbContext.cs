using ERP.Domain.Entities.Accounting;
using ERP.Domain.Entities.AI;
using ERP.Domain.Entities.Audit;
using ERP.Domain.Entities.BackgroundProcessing;
using ERP.Domain.Entities.Billing;
using ERP.Domain.Entities.CRM;
using ERP.Domain.Entities.Documents;
using ERP.Domain.Entities.Expenses;
using ERP.Domain.Entities.Idempotency;
using ERP.Domain.Entities.Notifications;
using ERP.Domain.Entities.Operations;
using ERP.Domain.Entities.Organization;
using ERP.Domain.Entities.Services;
using ERP.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Context;

public class FinoraDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public FinoraDbContext(DbContextOptions<FinoraDbContext> options)
        : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Organization
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();

    // CRM
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<CrmActivity> CrmActivities => Set<CrmActivity>();

    // Services & Contracts
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractService> ContractServices => Set<ContractService>();

    // Operations
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<Timesheet> Timesheets => Set<Timesheet>();
    public DbSet<TaskStatusHistory> TaskStatusHistories => Set<TaskStatusHistory>();

    // Documents
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentLink> DocumentLinks => Set<DocumentLink>();

    // Billing
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CreditNote> CreditNotes => Set<CreditNote>();

    // Expenses
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();

    // Accounting
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    // Idempotency
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

    // Notifications
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    // Audit & AI
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AIRequest> AIRequests => Set<AIRequest>();

    // Background Processing
    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Apply ASP.NET Core Identity configurations first.
        base.OnModelCreating(modelBuilder);

        // Apply all project entity configurations exactly once.
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(FinoraDbContext).Assembly);

        // Journal entry numbering sequence.
        // Generates unique sequential numbers:
        // JE-000001, JE-000002, ...
        modelBuilder.HasSequence<int>("JournalEntryNumbers")
            .StartsAt(1)
            .IncrementsBy(1);

        // Role-Permission relationship configuration.
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => new { x.RoleId, x.PermissionId });

            entity.HasOne(x => x.Role)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Permission)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Refresh Token configuration.
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.TokenHash)
                .IsUnique();

            entity.HasIndex(x => x.UserId);

            entity.Property(x => x.TokenHash)
                .HasMaxLength(200)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Permission configuration.
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.Code)
                .IsUnique();

            entity.Property(x => x.Code)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Module)
                .HasMaxLength(100)
                .IsRequired();
        });

        // Application User configuration.
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.HasIndex(x => x.EmployeeId);

            entity.HasOne(x => x.Employee)
                .WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
