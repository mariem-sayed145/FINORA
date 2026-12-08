namespace ERP.Application.Abstractions.Identity;


public static class PermissionConstants
{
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

    public static class Crm
    {
        public const string LeadsRead = "CRM.Leads.Read";
        public const string LeadsCreate = "CRM.Leads.Create";
        public const string LeadsUpdate = "CRM.Leads.Update";
        public const string LeadsQualify = "CRM.Leads.Qualify";

        public const string OpportunitiesRead = "CRM.Opportunities.Read";
        public const string OpportunitiesCreate = "CRM.Opportunities.Create";
        public const string OpportunitiesUpdate = "CRM.Opportunities.Update";
        public const string OpportunitiesMoveStage = "CRM.Opportunities.MoveStage";
        public const string OpportunitiesClose = "CRM.Opportunities.Close";
        public const string OpportunitiesConvert = "CRM.Opportunities.Convert";

        public const string ClientsRead = "CRM.Clients.Read";
        public const string ClientsCreate = "CRM.Clients.Create";
        public const string ClientsUpdate = "CRM.Clients.Update";
        public const string ClientsActivate = "CRM.Clients.Activate";
        public const string ClientsDelete = "CRM.Clients.Delete";

        public const string ActivitiesRead = "CRM.Activities.Read";
        public const string ActivitiesCreate = "CRM.Activities.Create";
    }

    public static class Services
    {
        public const string CatalogRead = "Services.Catalog.Read";
        public const string CatalogCreate = "Services.Catalog.Create";
        public const string CatalogUpdate = "Services.Catalog.Update";
        public const string CatalogActivate = "Services.Catalog.Activate";

        public const string ContractsRead = "Services.Contracts.Read";
        public const string ContractsCreate = "Services.Contracts.Create";
        public const string ContractsUpdate = "Services.Contracts.Update";
        public const string ContractsActivate = "Services.Contracts.Activate";
        public const string ContractsSuspend = "Services.Contracts.Suspend";
        public const string ContractsComplete = "Services.Contracts.Complete";
        public const string ContractsTerminate = "Services.Contracts.Terminate";

        public const string ContractServicesRead = "Services.ContractServices.Read";
        public const string ContractServicesManage = "Services.ContractServices.Manage";
    }

    public static class Operations
    {
        public const string AssignmentsRead = "Operations.Assignments.Read";
        public const string AssignmentsCreate = "Operations.Assignments.Create";
        public const string AssignmentsAssignManager = "Operations.Assignments.AssignManager";
        public const string AssignmentsManageLifecycle = "Operations.Assignments.ManageLifecycle";
        public const string AssignmentsComplete = "Operations.Assignments.Complete";

        public const string TasksRead = "Operations.Tasks.Read";
        public const string TasksCreate = "Operations.Tasks.Create";
        public const string TasksUpdate = "Operations.Tasks.Update";
        public const string TasksAssign = "Operations.Tasks.Assign";
        public const string TasksUpdateStatus = "Operations.Tasks.UpdateStatus";
        public const string WorkloadRead = "Operations.Workload.Read";

        public const string TimesheetsRead = "Operations.Timesheets.Read";
        public const string TimesheetsCreate = "Operations.Timesheets.Create";
        public const string TimesheetsUpdate = "Operations.Timesheets.Update";
        public const string TimesheetsSubmit = "Operations.Timesheets.Submit";
        public const string TimesheetsReview = "Operations.Timesheets.Review";
    }

    public static class Performance
    {
        public const string Read = "Performance.Read";
    }

    public static class Documents
    {
        public const string Read = "Documents.Read";
        public const string Upload = "Documents.Upload";
        public const string Update = "Documents.Update";
        public const string Delete = "Documents.Delete";
        public const string Associate = "Documents.Associate";
    }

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

    public static class Expenses
    {
        public const string CategoriesRead = "Expenses.Categories.Read";
        public const string CategoriesManage = "Expenses.Categories.Manage";
        public const string Read = "Expenses.Read";
        public const string Create = "Expenses.Create";
        public const string Update = "Expenses.Update";
        public const string Review = "Expenses.Review";
    }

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
        public const string Reconcile = "Accounting.Reconcile";
    }

    public static class Reports
    {
        public const string Generate = "Reports.Generate";
        public const string RevenueRead = "Reports.Revenue.Read";
        public const string ExpensesRead = "Reports.Expenses.Read";
        public const string ProfitAndLossRead = "Reports.ProfitAndLoss.Read";
        public const string CashFlowRead = "Reports.CashFlow.Read";
        public const string TrialBalanceRead = "Reports.TrialBalance.Read";
        public const string FinancialKpisRead = "Reports.FinancialKpis.Read";
        public const string AccountsReceivableRead = "Reports.AccountsReceivable.Read";
        public const string OperationalKpisRead = "Reports.OperationalKpis.Read";
    }

    public static class Ai
    {
        /// <summary>Allows submitting financial analysis requests.</summary>
        public const string FinancialAnalysisRequest = "Ai.FinancialAnalysis.Request";
        /// <summary>Allows submitting expense anomaly detection requests.</summary>
        public const string AnomalyDetectionRequest = "Ai.AnomalyDetection.Request";
        /// <summary>Allows submitting cash-flow forecast requests.</summary>
        public const string CashFlowForecastRequest = "Ai.CashFlowForecast.Request";
        /// <summary>Allows submitting report summary requests.</summary>
        public const string ReportSummaryRequest = "Ai.ReportSummary.Request";
        /// <summary>Allows reading the caller's AI jobs and results.</summary>
        public const string Read = "Ai.Read";
    }

    public static class Dashboards
    {
        public const string ManagementRead = "Dashboards.Management.Read";
        public const string FinanceRead = "Dashboards.Finance.Read";
        public const string ManagerRead = "Dashboards.Manager.Read";
        public const string EmployeeRead = "Dashboards.Employee.Read";
    }

    public static class Audit
    {
        public const string Read = "Audit.Read";
    }

    public static class Jobs
    {
        public const string Read = "Jobs.Read";
        public const string Cancel = "Jobs.Cancel";
    }

    public static class System
    {
        public const string HealthRead = "System.Health.Read";
    }

    public static readonly IReadOnlyList<string> All =
    [
        // Identity (8)
        Identity.UsersRead,
        Identity.UsersCreate,
        Identity.UsersUpdate,
        Identity.UsersDeactivate,
        Identity.RolesRead,
        Identity.RolesManage,
        Identity.PermissionsRead,
        Identity.PermissionsAssign,

        // Organization (8)
        Organization.DepartmentsRead,
        Organization.DepartmentsCreate,
        Organization.DepartmentsUpdate,
        Organization.DepartmentsActivate,
        Organization.EmployeesRead,
        Organization.EmployeesCreate,
        Organization.EmployeesUpdate,
        Organization.EmployeesActivate,

        // CRM (17)
        Crm.LeadsRead,
        Crm.LeadsCreate,
        Crm.LeadsUpdate,
        Crm.LeadsQualify,
        Crm.OpportunitiesRead,
        Crm.OpportunitiesCreate,
        Crm.OpportunitiesUpdate,
        Crm.OpportunitiesMoveStage,
        Crm.OpportunitiesClose,
        Crm.OpportunitiesConvert,
        Crm.ClientsRead,
        Crm.ClientsCreate,
        Crm.ClientsUpdate,
        Crm.ClientsActivate,
        Crm.ClientsDelete,
        Crm.ActivitiesRead,
        Crm.ActivitiesCreate,

        // Services & Contracts (13)
        Services.CatalogRead,
        Services.CatalogCreate,
        Services.CatalogUpdate,
        Services.CatalogActivate,
        Services.ContractsRead,
        Services.ContractsCreate,
        Services.ContractsUpdate,
        Services.ContractsActivate,
        Services.ContractsSuspend,
        Services.ContractsComplete,
        Services.ContractsTerminate,
        Services.ContractServicesRead,
        Services.ContractServicesManage,

        // Operations (16)
        Operations.AssignmentsRead,
        Operations.AssignmentsCreate,
        Operations.AssignmentsAssignManager,
        Operations.AssignmentsManageLifecycle,
        Operations.AssignmentsComplete,
        Operations.TasksRead,
        Operations.TasksCreate,
        Operations.TasksUpdate,
        Operations.TasksAssign,
        Operations.TasksUpdateStatus,
        Operations.WorkloadRead,
        Operations.TimesheetsRead,
        Operations.TimesheetsCreate,
        Operations.TimesheetsUpdate,
        Operations.TimesheetsSubmit,
        Operations.TimesheetsReview,
        Performance.Read,

        // Documents (5)
        Documents.Read,
        Documents.Upload,
        Documents.Update,
        Documents.Delete,
        Documents.Associate,

        // Billing (9)
        Billing.InvoicesRead,
        Billing.InvoicesCreate,
        Billing.InvoicesUpdate,
        Billing.InvoicesIssue,
        Billing.InvoicesCancel,
        Billing.InvoicesCredit,
        Billing.PaymentsRead,
        Billing.PaymentsRecord,
        Billing.PaymentsReverse,

        // Expenses (6)
        Expenses.CategoriesRead,
        Expenses.CategoriesManage,
        Expenses.Read,
        Expenses.Create,
        Expenses.Update,
        Expenses.Review,

        // Accounting (12)
        Accounting.AccountsRead,
        Accounting.AccountsManage,
        Accounting.JournalEntriesRead,
        Accounting.JournalEntriesCreate,
        Accounting.JournalEntriesUpdate,
        Accounting.JournalEntriesDelete,
        Accounting.JournalEntriesPost,
        Accounting.JournalEntriesReverse,
        Accounting.LedgerRead,
        Accounting.BalancesRead,
        Accounting.TrialBalanceRead,
        Accounting.Reconcile,

        // Reports (8)
        Reports.RevenueRead,
        Reports.Generate,
        Reports.ExpensesRead,
        Reports.ProfitAndLossRead,
        Reports.CashFlowRead,
        Reports.TrialBalanceRead,
        Reports.FinancialKpisRead,
        Reports.AccountsReceivableRead,
        Reports.OperationalKpisRead,

        // AI (5)
        Ai.FinancialAnalysisRequest,
        Ai.AnomalyDetectionRequest,
        Ai.CashFlowForecastRequest,
        Ai.ReportSummaryRequest,
        Ai.Read,

        // Dashboards (4)
        Dashboards.ManagementRead,
        Dashboards.FinanceRead,
        Dashboards.ManagerRead,
        Dashboards.EmployeeRead,

        // Audit, Jobs, System (4)
        Audit.Read,
        Jobs.Read,
        Jobs.Cancel,
        System.HealthRead
    ];

    public static readonly IReadOnlySet<string> AllSet =
        new HashSet<string>(All, StringComparer.OrdinalIgnoreCase);
}
