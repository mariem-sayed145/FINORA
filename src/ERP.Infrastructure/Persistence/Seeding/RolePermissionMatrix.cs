using ERP.Application.Common.Security;

namespace ERP.Infrastructure.Persistence.Seeding;

/// <summary>
/// Default permissions of the seeded system roles (BRD section 8 and the SRS section 5 matrix; cells the SRS
/// leaves as TBD are filled with a least-privilege proposal). Seeding only ever <b>adds</b> missing grants,
/// so permissions an administrator grants later through the API are never removed.
/// </summary>
public static class RolePermissionMatrix
{
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Defaults { get; } =
        new Dictionary<string, IReadOnlyList<string>>
        {
            ["Admin"] =
            [
                // Identity
                Permissions.Identity.UsersRead,
                Permissions.Identity.UsersCreate,
                Permissions.Identity.UsersUpdate,
                Permissions.Identity.UsersDeactivate,
                Permissions.Identity.RolesRead,
                Permissions.Identity.RolesManage,
                Permissions.Identity.PermissionsRead,
                Permissions.Identity.PermissionsAssign,
                // Organization
                Permissions.Organization.DepartmentsRead,
                Permissions.Organization.DepartmentsCreate,
                Permissions.Organization.DepartmentsUpdate,
                Permissions.Organization.DepartmentsActivate,
                Permissions.Organization.EmployeesRead,
                Permissions.Organization.EmployeesCreate,
                Permissions.Organization.EmployeesUpdate,
                Permissions.Organization.EmployeesActivate,
                // Audit
                Permissions.Audit.LogsRead,
                // System
                Permissions.SystemModule.JobsRead,
                Permissions.SystemModule.JobsCancel,
            ],
            ["Management"] =
            [
                // Organization
                Permissions.Organization.DepartmentsRead,
                Permissions.Organization.EmployeesRead,
                // CRM
                Permissions.Crm.LeadsRead,
                Permissions.Crm.OpportunitiesRead,
                Permissions.Crm.ClientsRead,
                Permissions.Crm.ActivitiesRead,
                // Contracts
                Permissions.Contracts.ServicesRead,
                Permissions.Contracts.ContractsRead,
                Permissions.Contracts.ContractedServicesRead,
                // Operations
                Permissions.Operations.AssignmentsRead,
                Permissions.Operations.TasksRead,
                Permissions.Operations.WorkloadRead,
                Permissions.Operations.TimesheetsRead,
                // Documents
                Permissions.Documents.DocumentsRead,
                // Billing
                Permissions.Billing.InvoicesRead,
                Permissions.Billing.PaymentsRead,
                // Expenses
                Permissions.Expenses.ExpensesRead,
                Permissions.Expenses.CategoriesRead,
                // Accounting
                Permissions.Accounting.AccountsRead,
                Permissions.Accounting.JournalEntriesRead,
                Permissions.Accounting.LedgerRead,
                Permissions.Accounting.BalancesRead,
                Permissions.Accounting.TrialBalanceRead,
                Permissions.Accounting.ReconciliationRead,
                // Reports
                Permissions.Reports.RevenueRead,
                Permissions.Reports.ExpensesRead,
                Permissions.Reports.ProfitAndLossRead,
                Permissions.Reports.CashFlowRead,
                Permissions.Reports.TrialBalanceRead,
                Permissions.Reports.FinancialKpisRead,
                Permissions.Reports.AccountsReceivableRead,
                Permissions.Reports.OperationalKpisRead,
                // Dashboards
                Permissions.Dashboards.ManagementRead,
                // Audit
                Permissions.Audit.LogsRead,
            ],
            ["Finance"] =
            [
                // CRM
                Permissions.Crm.ClientsRead,
                // Contracts
                Permissions.Contracts.ContractsRead,
                Permissions.Contracts.ContractedServicesRead,
                // Operations
                Permissions.Operations.TimesheetsRead,
                // Documents
                Permissions.Documents.DocumentsRead,
                // Billing
                Permissions.Billing.InvoicesRead,
                Permissions.Billing.InvoicesCreate,
                Permissions.Billing.InvoicesUpdate,
                Permissions.Billing.InvoicesIssue,
                Permissions.Billing.InvoicesCancel,
                Permissions.Billing.InvoicesCredit,
                Permissions.Billing.PaymentsRead,
                Permissions.Billing.PaymentsRecord,
                Permissions.Billing.PaymentsReverse,
                // Expenses
                Permissions.Expenses.ExpensesRead,
                Permissions.Expenses.ExpensesCreate,
                Permissions.Expenses.ExpensesUpdate,
                Permissions.Expenses.ExpensesApprove,
                Permissions.Expenses.CategoriesRead,
                Permissions.Expenses.CategoriesManage,
                // Accounting
                Permissions.Accounting.AccountsRead,
                Permissions.Accounting.AccountsManage,
                Permissions.Accounting.JournalEntriesRead,
                Permissions.Accounting.JournalEntriesCreate,
                Permissions.Accounting.JournalEntriesUpdate,
                Permissions.Accounting.JournalEntriesDelete,
                Permissions.Accounting.JournalEntriesPost,
                Permissions.Accounting.JournalEntriesReverse,
                Permissions.Accounting.LedgerRead,
                Permissions.Accounting.BalancesRead,
                Permissions.Accounting.TrialBalanceRead,
                Permissions.Accounting.ReconciliationRead,
                // Reports
                Permissions.Reports.RevenueRead,
                Permissions.Reports.ExpensesRead,
                Permissions.Reports.ProfitAndLossRead,
                Permissions.Reports.CashFlowRead,
                Permissions.Reports.TrialBalanceRead,
                Permissions.Reports.FinancialKpisRead,
                Permissions.Reports.AccountsReceivableRead,
                // Dashboards
                Permissions.Dashboards.FinanceRead,
                // Audit
                Permissions.Audit.LogsRead,
            ],
            ["HR"] =
            [
                // Organization
                Permissions.Organization.DepartmentsRead,
                Permissions.Organization.DepartmentsCreate,
                Permissions.Organization.DepartmentsUpdate,
                Permissions.Organization.DepartmentsActivate,
                Permissions.Organization.EmployeesRead,
                Permissions.Organization.EmployeesCreate,
                Permissions.Organization.EmployeesUpdate,
                Permissions.Organization.EmployeesActivate,
                // Documents
                Permissions.Documents.DocumentsRead,
            ],
            ["Sales"] =
            [
                // CRM
                Permissions.Crm.LeadsRead,
                Permissions.Crm.LeadsCreate,
                Permissions.Crm.LeadsUpdate,
                Permissions.Crm.LeadsChangeStatus,
                Permissions.Crm.OpportunitiesRead,
                Permissions.Crm.OpportunitiesCreate,
                Permissions.Crm.OpportunitiesUpdate,
                Permissions.Crm.OpportunitiesChangeStage,
                Permissions.Crm.OpportunitiesConvert,
                Permissions.Crm.ClientsRead,
                Permissions.Crm.ClientsCreate,
                Permissions.Crm.ClientsUpdate,
                Permissions.Crm.ClientsActivate,
                Permissions.Crm.ClientsDelete,
                Permissions.Crm.ActivitiesRead,
                Permissions.Crm.ActivitiesCreate,
                // Contracts
                Permissions.Contracts.ServicesRead,
                Permissions.Contracts.ServicesCreate,
                Permissions.Contracts.ServicesUpdate,
                Permissions.Contracts.ServicesActivate,
                Permissions.Contracts.ContractsRead,
                Permissions.Contracts.ContractsCreate,
                Permissions.Contracts.ContractsUpdate,
                Permissions.Contracts.ContractsChangeStatus,
                Permissions.Contracts.ContractedServicesRead,
                Permissions.Contracts.ContractedServicesManage,
                // Documents
                Permissions.Documents.DocumentsRead,
                Permissions.Documents.DocumentsUpload,
                Permissions.Documents.DocumentsUpdate,
            ],
            ["Manager"] =
            [
                // Organization
                Permissions.Organization.DepartmentsRead,
                Permissions.Organization.EmployeesRead,
                // CRM
                Permissions.Crm.ClientsRead,
                // Contracts
                Permissions.Contracts.ServicesRead,
                Permissions.Contracts.ContractsRead,
                Permissions.Contracts.ContractedServicesRead,
                // Operations
                Permissions.Operations.AssignmentsRead,
                Permissions.Operations.AssignmentsCreate,
                Permissions.Operations.AssignmentsManage,
                Permissions.Operations.TasksRead,
                Permissions.Operations.TasksCreate,
                Permissions.Operations.TasksUpdate,
                Permissions.Operations.TasksAssign,
                Permissions.Operations.TasksChangeStatus,
                Permissions.Operations.WorkloadRead,
                Permissions.Operations.TimesheetsRead,
                Permissions.Operations.TimesheetsApprove,
                // Documents
                Permissions.Documents.DocumentsRead,
                Permissions.Documents.DocumentsUpload,
                Permissions.Documents.DocumentsUpdate,
                // Reports
                Permissions.Reports.OperationalKpisRead,
                // Dashboards
                Permissions.Dashboards.ManagerRead,
            ],
            ["Employee"] =
            [
                // Operations
                Permissions.Operations.TasksRead,
                Permissions.Operations.TasksChangeStatus,
                Permissions.Operations.TimesheetsRead,
                Permissions.Operations.TimesheetsCreate,
                Permissions.Operations.TimesheetsUpdate,
                Permissions.Operations.TimesheetsSubmit,
                // Documents
                Permissions.Documents.DocumentsRead,
                Permissions.Documents.DocumentsUpload,
                // Dashboards
                Permissions.Dashboards.EmployeeRead,
            ],
        };
}
