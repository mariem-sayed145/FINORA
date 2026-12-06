# FINORA Permission Matrix

Implements SRS section 5 (*TBD Permission Matrix*). Cells that the BRD/SRS define are followed as written; cells the SRS leaves **TBD** are filled with a least-privilege proposal and should be confirmed by a product decision.

- A permission is checked by an authorization policy with the same name (`Module.Resource.Action`); the JWT carries the user's permissions as `permission` claims.
- Seeded defaults live in `RolePermissionMatrix` (`src/ERP.Infrastructure/Persistence/Seeding`). Admins can change grants later through `PUT /api/v1/roles/{id}/permissions`.
- Endpoints that only expose the caller's own data (`/auth/*`, `/notifications/*`) need authentication but no permission.
- Ownership rules (an Employee sees only their own tasks and timesheets, SRS-AUTHZ-003) are data-scope checks in the service layer and are **not** covered by this matrix.

Total permissions: 102.

## Identity

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Identity.Users.Read` — View Users | ✔ |  |  |  |  |  |  |
| `Identity.Users.Create` — Create Users | ✔ |  |  |  |  |  |  |
| `Identity.Users.Update` — Update Users | ✔ |  |  |  |  |  |  |
| `Identity.Users.Deactivate` — Deactivate Users | ✔ |  |  |  |  |  |  |
| `Identity.Roles.Read` — View Roles | ✔ |  |  |  |  |  |  |
| `Identity.Roles.Manage` — Manage Roles | ✔ |  |  |  |  |  |  |
| `Identity.Permissions.Read` — View Permissions | ✔ |  |  |  |  |  |  |
| `Identity.Permissions.Assign` — Assign Permissions | ✔ |  |  |  |  |  |  |

## Organization

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Organization.Departments.Read` — View Departments | ✔ | ✔ |  | ✔ |  | ✔ |  |
| `Organization.Departments.Create` — Create Departments | ✔ |  |  | ✔ |  |  |  |
| `Organization.Departments.Update` — Update Departments | ✔ |  |  | ✔ |  |  |  |
| `Organization.Departments.Activate` — Activate/Deactivate Departments | ✔ |  |  | ✔ |  |  |  |
| `Organization.Employees.Read` — View Employees | ✔ | ✔ |  | ✔ |  | ✔ |  |
| `Organization.Employees.Create` — Create Employees | ✔ |  |  | ✔ |  |  |  |
| `Organization.Employees.Update` — Update Employees | ✔ |  |  | ✔ |  |  |  |
| `Organization.Employees.Activate` — Activate/Deactivate Employees | ✔ |  |  | ✔ |  |  |  |

## CRM

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `CRM.Leads.Read` — View Leads |  | ✔ |  |  | ✔ |  |  |
| `CRM.Leads.Create` — Create Leads |  |  |  |  | ✔ |  |  |
| `CRM.Leads.Update` — Update Leads |  |  |  |  | ✔ |  |  |
| `CRM.Leads.ChangeStatus` — Change status of Leads |  |  |  |  | ✔ |  |  |
| `CRM.Opportunities.Read` — View Opportunities |  | ✔ |  |  | ✔ |  |  |
| `CRM.Opportunities.Create` — Create Opportunities |  |  |  |  | ✔ |  |  |
| `CRM.Opportunities.Update` — Update Opportunities |  |  |  |  | ✔ |  |  |
| `CRM.Opportunities.ChangeStage` — Move stage of Opportunities |  |  |  |  | ✔ |  |  |
| `CRM.Opportunities.Convert` — Convert Opportunities to Clients |  |  |  |  | ✔ |  |  |
| `CRM.Clients.Read` — View Clients |  | ✔ | ✔ |  | ✔ | ✔ |  |
| `CRM.Clients.Create` — Create Clients |  |  |  |  | ✔ |  |  |
| `CRM.Clients.Update` — Update Clients |  |  |  |  | ✔ |  |  |
| `CRM.Clients.Activate` — Activate/Deactivate Clients |  |  |  |  | ✔ |  |  |
| `CRM.Clients.Delete` — Delete Clients |  |  |  |  | ✔ |  |  |
| `CRM.Activities.Read` — View CRM Activities |  | ✔ |  |  | ✔ |  |  |
| `CRM.Activities.Create` — Log CRM Activities |  |  |  |  | ✔ |  |  |

## Contracts

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Contracts.Services.Read` — View Services Catalog |  | ✔ |  |  | ✔ | ✔ |  |
| `Contracts.Services.Create` — Create Services |  |  |  |  | ✔ |  |  |
| `Contracts.Services.Update` — Update Services |  |  |  |  | ✔ |  |  |
| `Contracts.Services.Activate` — Activate/Deactivate Services |  |  |  |  | ✔ |  |  |
| `Contracts.Contracts.Read` — View Contracts |  | ✔ | ✔ |  | ✔ | ✔ |  |
| `Contracts.Contracts.Create` — Create Contracts |  |  |  |  | ✔ |  |  |
| `Contracts.Contracts.Update` — Update Contracts |  |  |  |  | ✔ |  |  |
| `Contracts.Contracts.ChangeStatus` — Change Contract Status |  |  |  |  | ✔ |  |  |
| `Contracts.ContractedServices.Read` — View Contracted Services |  | ✔ | ✔ |  | ✔ | ✔ |  |
| `Contracts.ContractedServices.Manage` — Manage Contracted Services |  |  |  |  | ✔ |  |  |

## Operations

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Operations.Assignments.Read` — View Assignments |  | ✔ |  |  |  | ✔ |  |
| `Operations.Assignments.Create` — Create Assignments |  |  |  |  |  | ✔ |  |
| `Operations.Assignments.Manage` — Manage Assignments (assign manager, hold, resume, cancel, complete) |  |  |  |  |  | ✔ |  |
| `Operations.Tasks.Read` — View Tasks |  | ✔ |  |  |  | ✔ | ✔ |
| `Operations.Tasks.Create` — Create Tasks |  |  |  |  |  | ✔ |  |
| `Operations.Tasks.Update` — Update Tasks |  |  |  |  |  | ✔ |  |
| `Operations.Tasks.Assign` — Assign Tasks |  |  |  |  |  | ✔ |  |
| `Operations.Tasks.ChangeStatus` — Change Task Status |  |  |  |  |  | ✔ | ✔ |
| `Operations.Workload.Read` — View Employee Workload |  | ✔ |  |  |  | ✔ |  |
| `Operations.Timesheets.Read` — View Timesheets |  | ✔ | ✔ |  |  | ✔ | ✔ |
| `Operations.Timesheets.Create` — Create Timesheets |  |  |  |  |  |  | ✔ |
| `Operations.Timesheets.Update` — Update Timesheets |  |  |  |  |  |  | ✔ |
| `Operations.Timesheets.Submit` — Submit Timesheets |  |  |  |  |  |  | ✔ |
| `Operations.Timesheets.Approve` — Approve/Reject Timesheets |  |  |  |  |  | ✔ |  |

## Documents

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Documents.Documents.Read` — View Documents |  | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| `Documents.Documents.Upload` — Upload Documents |  |  |  |  | ✔ | ✔ | ✔ |
| `Documents.Documents.Update` — Update Documents and Associations |  |  |  |  | ✔ | ✔ |  |
| `Documents.Documents.Delete` — Delete Documents |  |  |  |  |  |  |  |

## Billing

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Billing.Invoices.Read` — View Invoices |  | ✔ | ✔ |  |  |  |  |
| `Billing.Invoices.Create` — Create Invoices |  |  | ✔ |  |  |  |  |
| `Billing.Invoices.Update` — Update Invoices |  |  | ✔ |  |  |  |  |
| `Billing.Invoices.Issue` — Issue Invoices |  |  | ✔ |  |  |  |  |
| `Billing.Invoices.Cancel` — Cancel Invoices |  |  | ✔ |  |  |  |  |
| `Billing.Invoices.Credit` — Issue Credit Notes |  |  | ✔ |  |  |  |  |
| `Billing.Payments.Read` — View Payments |  | ✔ | ✔ |  |  |  |  |
| `Billing.Payments.Record` — Record Payments |  |  | ✔ |  |  |  |  |
| `Billing.Payments.Reverse` — Reverse Payments |  |  | ✔ |  |  |  |  |

## Expenses

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Expenses.Expenses.Read` — View Expenses |  | ✔ | ✔ |  |  |  |  |
| `Expenses.Expenses.Create` — Create Expenses |  |  | ✔ |  |  |  |  |
| `Expenses.Expenses.Update` — Update Expenses |  |  | ✔ |  |  |  |  |
| `Expenses.Expenses.Approve` — Approve/Reject Expenses |  |  | ✔ |  |  |  |  |
| `Expenses.Categories.Read` — View Expense Categories |  | ✔ | ✔ |  |  |  |  |
| `Expenses.Categories.Manage` — Manage Expense Categories |  |  | ✔ |  |  |  |  |

## Accounting

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Accounting.Accounts.Read` — View Chart of Accounts |  | ✔ | ✔ |  |  |  |  |
| `Accounting.Accounts.Manage` — Manage Chart of Accounts |  |  | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Read` — View Journal Entries |  | ✔ | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Create` — Create Journal Entries |  |  | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Update` — Update Journal Entries and Lines |  |  | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Delete` — Delete Journal Entries |  |  | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Post` — Post Journal Entries |  |  | ✔ |  |  |  |  |
| `Accounting.JournalEntries.Reverse` — Reverse Journal Entries |  |  | ✔ |  |  |  |  |
| `Accounting.Ledger.Read` — View General Ledger |  | ✔ | ✔ |  |  |  |  |
| `Accounting.Balances.Read` — View Account Balances |  | ✔ | ✔ |  |  |  |  |
| `Accounting.TrialBalance.Read` — View Trial Balance |  | ✔ | ✔ |  |  |  |  |
| `Accounting.Reconciliation.Read` — View Reconciliation |  | ✔ | ✔ |  |  |  |  |

## Reports

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Reports.Revenue.Read` — View Revenue Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.Expenses.Read` — View Expenses Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.ProfitAndLoss.Read` — View Profit and Loss Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.CashFlow.Read` — View Cash Flow Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.TrialBalance.Read` — View Trial Balance Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.FinancialKpis.Read` — View Financial KPIs |  | ✔ | ✔ |  |  |  |  |
| `Reports.AccountsReceivable.Read` — View Accounts Receivable Report |  | ✔ | ✔ |  |  |  |  |
| `Reports.OperationalKpis.Read` — View Operational KPIs |  | ✔ |  |  |  | ✔ |  |

## Dashboards

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Dashboards.Management.Read` — View Management Dashboard |  | ✔ |  |  |  |  |  |
| `Dashboards.Finance.Read` — View Finance Dashboard |  |  | ✔ |  |  |  |  |
| `Dashboards.Manager.Read` — View Manager Dashboard |  |  |  |  |  | ✔ |  |
| `Dashboards.Employee.Read` — View Employee Dashboard |  |  |  |  |  |  | ✔ |

## Audit

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Audit.Logs.Read` — View Audit Logs | ✔ | ✔ | ✔ |  |  |  |  |

## System

| Permission | Admin | Management | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `System.Jobs.Read` — View Background Jobs | ✔ |  |  |  |  |  |  |
| `System.Jobs.Cancel` — Cancel Background Jobs | ✔ |  |  |  |  |  |  |
