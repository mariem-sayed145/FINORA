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
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Persistence.Context;

public class FinoraDbContext : DbContext
{
    public FinoraDbContext(DbContextOptions<FinoraDbContext> options) : base(options)
    {}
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

    // Expenses
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();

    // Accounting
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();

    // Idempotency (Idempotency-Key header on financial commands)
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
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinoraDbContext).Assembly);
        // Hands out journal entry numbers (JE-000001, JE-000002, ...). A sequence never gives the same
        // number twice, even when two entries are created at the same moment.
        modelBuilder.HasSequence<int>("JournalEntryNumbers").StartsAt(1).IncrementsBy(1);

        base.OnModelCreating(modelBuilder);
    }
}