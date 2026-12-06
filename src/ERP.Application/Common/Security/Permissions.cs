namespace ERP.Application.Common.Security;

/// <summary>A permission that can be granted to a role.</summary>
/// <param name="Id">Stable identifier used when the permission is seeded.</param>
/// <param name="Code">Unique code, <c>Module.Resource.Action</c>; also the authorization policy name.</param>
/// <param name="Name">Human-readable name shown in the permission catalog.</param>
/// <param name="Module">Module the permission belongs to.</param>
public sealed record PermissionDefinition(Guid Id, string Code, string Name, string Module);

/// <summary>
/// Single source of truth for every permission in FINORA. Each constant is both the permission code stored
/// in the database / JWT <c>permission</c> claim and the name of the authorization policy that checks it,
/// so controllers use <c>[Authorize(Policy = Permissions.Billing.InvoicesRead)]</c> instead of string literals.
/// </summary>
/// <remarks>
/// Adding a permission: add the constant here, add it to <see cref="Definitions"/>, then grant it to roles in
/// <c>RolePermissionMatrix</c>. Policies are registered automatically from <see cref="All"/> at startup.
/// </remarks>
public static class Permissions
{
    /// <summary>Permissions of the Identity module.</summary>
    public static class Identity
    {
        public const string UsersRead = "Identity.Users.Read";
        public const string UsersCreate = "Identity.Users.Create";
        public const string UsersUpdate = "Identity.Users.Update";
        public const string UsersDeactivate = "Identity.Users.Deactivate";
        public const string RolesRead = "Identity.Roles.Read";
        public const string RolesManage = "Identity.Roles.Manage";
        public const string PermissionsRead = "Identity.Permissions.Read";
        public const string PermissionsAssign = "Identity.Permissions.Assign";
    }

    /// <summary>Permissions of the Organization module.</summary>
    public static class Organization
    {
        public const string DepartmentsRead = "Organization.Departments.Read";
        public const string DepartmentsCreate = "Organization.Departments.Create";
        public const string DepartmentsUpdate = "Organization.Departments.Update";
        public const string DepartmentsActivate = "Organization.Departments.Activate";
        public const string EmployeesRead = "Organization.Employees.Read";
        public const string EmployeesCreate = "Organization.Employees.Create";
        public const string EmployeesUpdate = "Organization.Employees.Update";
        public const string EmployeesActivate = "Organization.Employees.Activate";
    }

    /// <summary>Permissions of the CRM module.</summary>
    public static class Crm
    {
        public const string LeadsRead = "CRM.Leads.Read";
        public const string LeadsCreate = "CRM.Leads.Create";
        public const string LeadsUpdate = "CRM.Leads.Update";
        public const string LeadsChangeStatus = "CRM.Leads.ChangeStatus";
        public const string OpportunitiesRead = "CRM.Opportunities.Read";
        public const string OpportunitiesCreate = "CRM.Opportunities.Create";
        public const string OpportunitiesUpdate = "CRM.Opportunities.Update";
        public const string OpportunitiesChangeStage = "CRM.Opportunities.ChangeStage";
        public const string OpportunitiesConvert = "CRM.Opportunities.Convert";
        public const string ClientsRead = "CRM.Clients.Read";
        public const string ClientsCreate = "CRM.Clients.Create";
        public const string ClientsUpdate = "CRM.Clients.Update";
        public const string ClientsActivate = "CRM.Clients.Activate";
        public const string ClientsDelete = "CRM.Clients.Delete";
        public const string ActivitiesRead = "CRM.Activities.Read";
        public const string ActivitiesCreate = "CRM.Activities.Create";
    }

    /// <summary>Permissions of the Contracts module.</summary>
    public static class Contracts
    {
        public const string ServicesRead = "Contracts.Services.Read";
        public const string ServicesCreate = "Contracts.Services.Create";
        public const string ServicesUpdate = "Contracts.Services.Update";
        public const string ServicesActivate = "Contracts.Services.Activate";
        public const string ContractsRead = "Contracts.Contracts.Read";
        public const string ContractsCreate = "Contracts.Contracts.Create";
        public const string ContractsUpdate = "Contracts.Contracts.Update";
        public const string ContractsChangeStatus = "Contracts.Contracts.ChangeStatus";
        public const string ContractedServicesRead = "Contracts.ContractedServices.Read";
        public const string ContractedServicesManage = "Contracts.ContractedServices.Manage";
    }

    /// <summary>Permissions of the Operations module.</summary>
    public static class Operations
    {
        public const string AssignmentsRead = "Operations.Assignments.Read";
        public const string AssignmentsCreate = "Operations.Assignments.Create";
        public const string AssignmentsManage = "Operations.Assignments.Manage";
        public const string TasksRead = "Operations.Tasks.Read";
        public const string TasksCreate = "Operations.Tasks.Create";
        public const string TasksUpdate = "Operations.Tasks.Update";
        public const string TasksAssign = "Operations.Tasks.Assign";
        public const string TasksChangeStatus = "Operations.Tasks.ChangeStatus";
        public const string WorkloadRead = "Operations.Workload.Read";
        public const string TimesheetsRead = "Operations.Timesheets.Read";
        public const string TimesheetsCreate = "Operations.Timesheets.Create";
        public const string TimesheetsUpdate = "Operations.Timesheets.Update";
        public const string TimesheetsSubmit = "Operations.Timesheets.Submit";
        public const string TimesheetsApprove = "Operations.Timesheets.Approve";
    }

    /// <summary>Permissions of the Documents module.</summary>
    public static class Documents
    {
        public const string DocumentsRead = "Documents.Documents.Read";
        public const string DocumentsUpload = "Documents.Documents.Upload";
        public const string DocumentsUpdate = "Documents.Documents.Update";
        public const string DocumentsDelete = "Documents.Documents.Delete";
    }

    /// <summary>Permissions of the Billing module.</summary>
    public static class Billing
    {
        public const string InvoicesRead = "Billing.Invoices.Read";
        public const string InvoicesCreate = "Billing.Invoices.Create";
        public const string InvoicesUpdate = "Billing.Invoices.Update";
        public const string InvoicesIssue = "Billing.Invoices.Issue";
        public const string InvoicesCancel = "Billing.Invoices.Cancel";
        public const string InvoicesCredit = "Billing.Invoices.Credit";
        public const string PaymentsRead = "Billing.Payments.Read";
        public const string PaymentsRecord = "Billing.Payments.Record";
        public const string PaymentsReverse = "Billing.Payments.Reverse";
    }

    /// <summary>Permissions of the Expenses module.</summary>
    public static class Expenses
    {
        public const string ExpensesRead = "Expenses.Expenses.Read";
        public const string ExpensesCreate = "Expenses.Expenses.Create";
        public const string ExpensesUpdate = "Expenses.Expenses.Update";
        public const string ExpensesApprove = "Expenses.Expenses.Approve";
        public const string CategoriesRead = "Expenses.Categories.Read";
        public const string CategoriesManage = "Expenses.Categories.Manage";
    }

    /// <summary>Permissions of the Accounting module.</summary>
    public static class Accounting
    {
        public const string AccountsRead = "Accounting.Accounts.Read";
        public const string AccountsManage = "Accounting.Accounts.Manage";
        public const string JournalEntriesRead = "Accounting.JournalEntries.Read";
        public const string JournalEntriesCreate = "Accounting.JournalEntries.Create";
        public const string JournalEntriesUpdate = "Accounting.JournalEntries.Update";
        public const string JournalEntriesDelete = "Accounting.JournalEntries.Delete";
        public const string JournalEntriesPost = "Accounting.JournalEntries.Post";
        public const string JournalEntriesReverse = "Accounting.JournalEntries.Reverse";
        public const string LedgerRead = "Accounting.Ledger.Read";
        public const string BalancesRead = "Accounting.Balances.Read";
        public const string TrialBalanceRead = "Accounting.TrialBalance.Read";
        public const string ReconciliationRead = "Accounting.Reconciliation.Read";
    }

    /// <summary>Permissions of the Reports module.</summary>
    public static class Reports
    {
        public const string RevenueRead = "Reports.Revenue.Read";
        public const string ExpensesRead = "Reports.Expenses.Read";
        public const string ProfitAndLossRead = "Reports.ProfitAndLoss.Read";
        public const string CashFlowRead = "Reports.CashFlow.Read";
        public const string TrialBalanceRead = "Reports.TrialBalance.Read";
        public const string FinancialKpisRead = "Reports.FinancialKpis.Read";
        public const string AccountsReceivableRead = "Reports.AccountsReceivable.Read";
        public const string OperationalKpisRead = "Reports.OperationalKpis.Read";
    }

    /// <summary>Permissions of the Dashboards module.</summary>
    public static class Dashboards
    {
        public const string ManagementRead = "Dashboards.Management.Read";
        public const string FinanceRead = "Dashboards.Finance.Read";
        public const string ManagerRead = "Dashboards.Manager.Read";
        public const string EmployeeRead = "Dashboards.Employee.Read";
    }

    /// <summary>Permissions of the Audit module.</summary>
    public static class Audit
    {
        public const string LogsRead = "Audit.Logs.Read";
    }

    /// <summary>Permissions of the System module.</summary>
    public static class SystemModule
    {
        public const string JobsRead = "System.Jobs.Read";
        public const string JobsCancel = "System.Jobs.Cancel";
    }

    /// <summary>Every permission with its seed id, display name and module.</summary>
    public static IReadOnlyList<PermissionDefinition> Definitions { get; } =
    [
        new(Guid.Parse("22222222-2222-2222-2222-222222222201"), Identity.UsersRead, "View Users", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222202"), Identity.UsersCreate, "Create Users", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222203"), Identity.UsersUpdate, "Update Users", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222204"), Identity.UsersDeactivate, "Deactivate Users", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222205"), Identity.RolesRead, "View Roles", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222206"), Identity.RolesManage, "Manage Roles", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222207"), Identity.PermissionsRead, "View Permissions", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222208"), Identity.PermissionsAssign, "Assign Permissions", "Identity"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222301"), Organization.DepartmentsRead, "View Departments", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222302"), Organization.DepartmentsCreate, "Create Departments", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222303"), Organization.DepartmentsUpdate, "Update Departments", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222304"), Organization.DepartmentsActivate, "Activate/Deactivate Departments", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222305"), Organization.EmployeesRead, "View Employees", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222306"), Organization.EmployeesCreate, "Create Employees", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222307"), Organization.EmployeesUpdate, "Update Employees", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222308"), Organization.EmployeesActivate, "Activate/Deactivate Employees", "Organization"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222401"), Crm.LeadsRead, "View Leads", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222402"), Crm.LeadsCreate, "Create Leads", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222403"), Crm.LeadsUpdate, "Update Leads", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222404"), Crm.LeadsChangeStatus, "Change status of Leads", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222405"), Crm.OpportunitiesRead, "View Opportunities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222406"), Crm.OpportunitiesCreate, "Create Opportunities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222407"), Crm.OpportunitiesUpdate, "Update Opportunities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222408"), Crm.OpportunitiesChangeStage, "Move stage of Opportunities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222409"), Crm.OpportunitiesConvert, "Convert Opportunities to Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222410"), Crm.ClientsRead, "View Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222411"), Crm.ClientsCreate, "Create Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222412"), Crm.ClientsUpdate, "Update Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222413"), Crm.ClientsActivate, "Activate/Deactivate Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222414"), Crm.ClientsDelete, "Delete Clients", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222415"), Crm.ActivitiesRead, "View CRM Activities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222416"), Crm.ActivitiesCreate, "Log CRM Activities", "CRM"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222501"), Contracts.ServicesRead, "View Services Catalog", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222502"), Contracts.ServicesCreate, "Create Services", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222503"), Contracts.ServicesUpdate, "Update Services", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222504"), Contracts.ServicesActivate, "Activate/Deactivate Services", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222505"), Contracts.ContractsRead, "View Contracts", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222506"), Contracts.ContractsCreate, "Create Contracts", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222507"), Contracts.ContractsUpdate, "Update Contracts", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222508"), Contracts.ContractsChangeStatus, "Change Contract Status", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222509"), Contracts.ContractedServicesRead, "View Contracted Services", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222510"), Contracts.ContractedServicesManage, "Manage Contracted Services", "Contracts"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222601"), Operations.AssignmentsRead, "View Assignments", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222602"), Operations.AssignmentsCreate, "Create Assignments", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222603"), Operations.AssignmentsManage, "Manage Assignments (assign manager, hold, resume, cancel, complete)", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222604"), Operations.TasksRead, "View Tasks", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222605"), Operations.TasksCreate, "Create Tasks", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222606"), Operations.TasksUpdate, "Update Tasks", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222607"), Operations.TasksAssign, "Assign Tasks", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222608"), Operations.TasksChangeStatus, "Change Task Status", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222609"), Operations.WorkloadRead, "View Employee Workload", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222610"), Operations.TimesheetsRead, "View Timesheets", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222611"), Operations.TimesheetsCreate, "Create Timesheets", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222612"), Operations.TimesheetsUpdate, "Update Timesheets", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222613"), Operations.TimesheetsSubmit, "Submit Timesheets", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222614"), Operations.TimesheetsApprove, "Approve/Reject Timesheets", "Operations"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222701"), Documents.DocumentsRead, "View Documents", "Documents"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222702"), Documents.DocumentsUpload, "Upload Documents", "Documents"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222703"), Documents.DocumentsUpdate, "Update Documents and Associations", "Documents"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222704"), Documents.DocumentsDelete, "Delete Documents", "Documents"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222801"), Billing.InvoicesRead, "View Invoices", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222802"), Billing.InvoicesCreate, "Create Invoices", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222803"), Billing.InvoicesUpdate, "Update Invoices", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222804"), Billing.InvoicesIssue, "Issue Invoices", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222805"), Billing.InvoicesCancel, "Cancel Invoices", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222806"), Billing.InvoicesCredit, "Issue Credit Notes", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222807"), Billing.PaymentsRead, "View Payments", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222808"), Billing.PaymentsRecord, "Record Payments", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222809"), Billing.PaymentsReverse, "Reverse Payments", "Billing"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222901"), Expenses.ExpensesRead, "View Expenses", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222902"), Expenses.ExpensesCreate, "Create Expenses", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222903"), Expenses.ExpensesUpdate, "Update Expenses", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222904"), Expenses.ExpensesApprove, "Approve/Reject Expenses", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222905"), Expenses.CategoriesRead, "View Expense Categories", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222906"), Expenses.CategoriesManage, "Manage Expense Categories", "Expenses"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223001"), Accounting.AccountsRead, "View Chart of Accounts", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223002"), Accounting.AccountsManage, "Manage Chart of Accounts", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223003"), Accounting.JournalEntriesRead, "View Journal Entries", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223004"), Accounting.JournalEntriesCreate, "Create Journal Entries", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223005"), Accounting.JournalEntriesUpdate, "Update Journal Entries and Lines", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223006"), Accounting.JournalEntriesDelete, "Delete Journal Entries", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223007"), Accounting.JournalEntriesPost, "Post Journal Entries", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223008"), Accounting.JournalEntriesReverse, "Reverse Journal Entries", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223009"), Accounting.LedgerRead, "View General Ledger", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223010"), Accounting.BalancesRead, "View Account Balances", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223011"), Accounting.TrialBalanceRead, "View Trial Balance", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223012"), Accounting.ReconciliationRead, "View Reconciliation", "Accounting"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223101"), Reports.RevenueRead, "View Revenue Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223102"), Reports.ExpensesRead, "View Expenses Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223103"), Reports.ProfitAndLossRead, "View Profit and Loss Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223104"), Reports.CashFlowRead, "View Cash Flow Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223105"), Reports.TrialBalanceRead, "View Trial Balance Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223106"), Reports.FinancialKpisRead, "View Financial KPIs", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223107"), Reports.AccountsReceivableRead, "View Accounts Receivable Report", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223108"), Reports.OperationalKpisRead, "View Operational KPIs", "Reports"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223201"), Dashboards.ManagementRead, "View Management Dashboard", "Dashboards"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223202"), Dashboards.FinanceRead, "View Finance Dashboard", "Dashboards"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223203"), Dashboards.ManagerRead, "View Manager Dashboard", "Dashboards"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223204"), Dashboards.EmployeeRead, "View Employee Dashboard", "Dashboards"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223301"), Audit.LogsRead, "View Audit Logs", "Audit"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223401"), SystemModule.JobsRead, "View Background Jobs", "System"),
        new(Guid.Parse("22222222-2222-2222-2222-222222223402"), SystemModule.JobsCancel, "Cancel Background Jobs", "System"),
    ];

    /// <summary>All permission codes; used to register one authorization policy per permission.</summary>
    public static IReadOnlyList<string> All { get; } = Definitions.Select(d => d.Code).ToArray();
}
