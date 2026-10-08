# FINORA Module Architecture

| Item | Value |
| --- | --- |
| Version | 1.0 (Draft) |
| Date | 7 October 2026 |
| Scope | Business modules only: boundaries, ownership, dependencies, communication |
| Sources | SRS (primary), DB Requirements, BRD. **API Specification: see note** |
| Excluded | System/deployment/infrastructure architecture, code, SQL, final ERD |

> **Source note.** In this conversation I produced the BRD, SRS, and DB Requirements. **No API Specification was produced or attached.** Endpoint mapping in §9 and §31 therefore uses **provisional endpoints** derived from SRS requirements and SRS-API conventions. Reconcile them with your finalized API Specification; any mismatch changes only the mapping tables, not module boundaries.
> 
> **Refinement of the earlier architecture draft.** I merged *Billing* and *Expenses* into one **Finance** module (two internal sub-areas), to reduce module count and align with your Finance/Accounting split. All other module decisions are unchanged.

**Labels:** **Confirmed** (in documents) · **Recommended** (architectural choice) · **TBD** (needs decision; dependency stated).

---

## 1. Purpose and Approach

This document answers: what the modules are, why each exists, what each owns and does not own, which APIs and data belong to it, how modules depend on and talk to each other, and who owns each business rule.

**Approach:** Modular Monolith (one deployable, strict logical boundaries). A module is a **business capability with its own rules and lifecycle**, not a table. Cross-module access happens only through a module's published **Contracts** (query interfaces, DTOs, events).

### 1.1 Grouping decisions (summary; reasoning in §18–§20)

| Question | Decision | Status |
| --- | --- | --- |
| Leads, Opportunities, Clients together? | **Yes — CRM** (one pipeline, one owner: Sales) | Recommended |
| Contracts and Services inside CRM? | **No — separate "Contracts & Services"** | Recommended (SRS lists them under CRM requirements; merging is an acceptable fallback) |
| Assignments, Tasks, Timesheets together? | **Yes — Operations** | Recommended |
| Documents inside Operations? | **No — separate Documents** (attach to tasks, contracts, clients, expenses) | Recommended |
| Invoices, Payments, Expenses together? | **Yes — Finance** (one actor: Finance; all feed Accounting) | Recommended |
| Finance and Accounting merged? | **No** — operational documents vs authoritative books | Confirmed principle (BRU-04), module split Recommended |
| Reporting and Dashboards together? | **Yes — Reporting** | Recommended |
| Notifications, Audit separate? | **Yes** — own data and rules | Confirmed capabilities, separation Recommended |

---

## 2. Module Catalog

| Module | Purpose | Main Responsibilities | Owned Data | Depends On |
| --- | --- | --- | --- | --- |
| **Identity & Access** | Know who the user is and what they may do | Accounts, roles, permissions, tokens, authorization evaluation | User, Role, Permission, UserRole, RolePermission, RefreshToken | Organization (read/event), Audit |
| **Organization** | Company structure and people | Departments, employees | Department, Employee | Audit |
| **CRM** | Win business | Leads, opportunities, client creation/management, CRM activities | Lead, Opportunity, Client, CrmActivity | Identity, Audit |
| **Contracts & Services** | Define what was sold | Service catalog, contracts, contracted services, contract lifecycle | Service, Contract, ContractService | CRM (read), Identity, Audit |
| **Operations** | Deliver the work | Assignments, tasks, timesheets, workload, progress | Assignment, Task, TaskStatusHistory (cond.), Timesheet | Contracts, Organization, Documents (contract), Identity, Audit |
| **Documents** | Evidence and files | File metadata, links to business entities, access delegation | Document, DocumentLink | Identity, Audit |
| **Finance** | Bill and record costs | Invoices, invoice math, payments, balances, overdue detection, expenses, categories | Invoice, InvoiceLine, Payment, ExpenseCategory, Expense | CRM, Contracts, Operations, Organization, Documents, Identity, Audit |
| **Accounting** | Authoritative books | Chart of accounts, journal entries, posting, ledger, balances, trial balance | Account, JournalEntry, JournalEntryLine, FiscalPeriod (cond.) | Finance (events), Identity, Audit |
| **Reporting** | Management visibility | Financial/operational reports, KPIs, dashboards, report runs | ReportRun (cond.) | Accounting, Finance, Operations, CRM/Contracts (lookups), Identity |
| **AI Intelligence** | Advisory analysis | Analysis, anomaly detection, forecasting, summarization | AIRequest, AIResult (cond.), AnomalyFlag (cond.) | Reporting, Finance (expense history), Identity, Audit |
| **Notifications** | Timely awareness | Recipient resolution, notification persistence, real-time delivery | Notification, UserNotification, NotificationPreference (cond.) | Identity (read); events from business modules |
| **Audit** | Accountability | Append-only audit records and review | AuditLog | Identity (authorization only) |

**Platform capabilities that are not business modules:** background job processing (BackgroundJob), shared kernel (technical primitives only), observability.

**Module classes:** *Core business* (CRM, Contracts, Operations, Finance, Accounting) · *Supporting* (Identity, Organization, Documents, Audit, Notifications) · *Insight* (Reporting, AI).

---

## 3. Module Responsibility

Roles are from the BRD; permission codes and data-scope rules are **TBD** (SRS §5). FINORA serves a single company, so "organization scope" means ownership/department data scope, not tenancy.

### 3.1 Identity & Access

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Control who enters FINORA and what they can do (BR-FR-003–006) |
| Responsibilities | Account lifecycle, credential verification, tokens (access/refresh), role and permission assignment, permission evaluation for all modules, session revocation, security event recording |
| Non-responsibilities | Employee master data, business roles' business rules, audit storage, notification delivery |
| Use cases | Create/deactivate account, login/refresh/logout, assign roles, update role permissions |
| Domain concepts | User, Role, Permission, UserRole, RolePermission, RefreshToken (aggregate roots: User, Role) |
| Owned data | As catalog |
| APIs | `auth/*`, `users*`, `roles*`, `permissions` |
| Commands | Login, RefreshToken, Logout, CreateUser, DeactivateUser, ReactivateUser, AssignUserRoles, UpdateRolePermissions |
| Queries | GetUser(s), GetRoles, GetPermissions, GetCurrentUserContext |
| Business rules | One account per employee (TBC); inactive/locked cannot sign in; last Admin protected; permission changes audited |
| Authorization | Admin only (BRD) |
| Dependencies | Organization (employee lookup, read), Audit |
| Events | Publishes UserDeactivated, PermissionsChanged; consumes EmployeeDeactivated (TBC) |
| Communication | Contracts interface used by all modules (current user, permission check); events for changes |

### 3.2 Organization

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Maintain departments and employees (BR-FR-001–002) |
| Responsibilities | Employee/department records, status (Active/Inactive), reporting line (TBD) |
| Non-responsibilities | User accounts/roles, task allocation, workload (Operations), payroll (out of scope) |
| Use cases | Manage departments/employees, deactivate employee |
| Domain concepts | Department, Employee |
| APIs | `departments*`, `employees*` (workload route belongs to Operations) |
| Commands | CreateDepartment, UpdateDepartment, DeactivateDepartment, CreateEmployee, UpdateEmployee, DeactivateEmployee, ReactivateEmployee |
| Queries | GetEmployee(s), GetDepartment(s), EmployeeLookup |
| Business rules | Unique code/email; inactive employees receive no new work (enforced by Operations using lookup) |
| Authorization | HR (BRD); Admin/Management/Manager views TBD |
| Dependencies | Audit |
| Events | Publishes EmployeeDeactivated |
| Communication | Query contract (lookup) + event |

### 3.3 CRM

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Manage the sales pipeline from lead to client (BR-FR-007–013) |
| Responsibilities | Lead qualification, opportunity stages, win/loss, conversion to client, client master data, CRM activities |
| Non-responsibilities | Contract terms, service catalog, invoices, delivery |
| Use cases | Create/qualify/disqualify lead; create opportunity; change stage; mark won/lost; convert to client; manage client |
| Domain concepts | Lead, Opportunity, Client, CrmActivity (roots: Lead, Opportunity, Client) |
| APIs | `leads*`, `opportunities*`, `clients*`, `crm-activities` |
| Commands | CreateLead, UpdateLead, QualifyLead, DisqualifyLead, CreateOpportunity, ChangeOpportunityStage, MarkOpportunityWon/Lost, ConvertOpportunityToClient, CreateClient, UpdateClient, DeactivateClient, RecordCrmActivity |
| Queries | GetLead(s), GetOpportunity/ies, GetClient(s), ClientLookup |
| Business rules | Only Qualified lead → opportunity; only Won opportunity → client; no duplicate clients; clients with history are deactivated, not deleted (BRP-02/05, Proposed) |
| Authorization | Sales (BRD); ownership scope TBD |
| Dependencies | Identity, Audit |
| Events | LeadQualified, OpportunityConverted, ClientCreated |
| Communication | Query contract (ClientLookup); events |

### 3.4 Contracts & Services

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Formalize what was sold and under which terms (BR-FR-014–017) |
| Responsibilities | Service catalog, contract drafting, contracted services (price, billing basis), lifecycle transitions |
| Non-responsibilities | Client master data, assignments/tasks, invoices, payments |
| Use cases | Create contract, add services, activate/suspend/resume/complete/terminate, maintain catalog |
| Domain concepts | Contract (root, owns ContractService), Service (catalog) |
| APIs | `contracts*`, `contracts/{id}/services`, `services*` |
| Commands | CreateContract, UpdateContract, AddContractService, RemoveContractService, ActivateContract, SuspendContract, ResumeContract, CompleteContract, TerminateContract, Create/Update/DeactivateService |
| Queries | GetContract(s), GetContractServices, GetService(s), ContractServiceLookup |
| Business rules | One client per contract; ≥1 service to activate; start ≤ end; valid transitions only; changes audited (SRS-CRM-003/006) |
| Authorization | Sales (BRD); Management approval TBD (OQ-02) |
| Dependencies | CRM (client lookup), Identity, Audit |
| Events | ContractCreated, ContractStatusChanged |
| Communication | Query contracts; events |

### 3.5 Operations

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Deliver contracted work (BR-FR-018–025, 028–029) |
| Responsibilities | Assignments, accountable manager, tasks, task status/priority/deadline, assignee, timesheets, workload and progress, deadline scanning |
| Non-responsibilities | Contract status, pricing, invoicing, whether work was billed, document storage |
| Use cases | Create assignment, assign manager/employee, create/update tasks, change status, complete assignment, record/submit timesheet |
| Domain concepts | Assignment, Task, Timesheet (roots each); TaskStatusHistory (conditional) |
| APIs | `assignments*`, `tasks*`, `timesheets*`, `employees/{id}/workload` |
| Commands | CreateAssignment, ReassignManager, CompleteAssignment, CancelAssignment, CreateTask, UpdateTask, AssignTask, ChangeTaskStatus, CompleteTask, RecordTimesheet, SubmitTimesheet (+ Approve/Reject, TBD) |
| Queries | GetAssignments, GetAssignmentProgress, GetTasks, GetEmployeeWorkload, GetTimesheets, BillableWorkFacts |
| Business rules | Assignment only from an Active contract's service (BRP-03, Proposed); tasks belong to one assignment; single assignee (BRP-04, Proposed); employee Active; transitions valid; completion requires tasks done |
| Authorization | Manager (assignments/tasks), Employee (own), Management view TBD |
| Dependencies | Contracts (read, events), Organization (read), Documents (access contract), Identity, Audit |
| Events | AssignmentCreated, TaskAssigned, TaskStatusChanged, TaskCompleted, AssignmentCompleted, TaskDeadlineApproaching, TaskOverdue; consumes ContractStatusChanged, EmployeeDeactivated |
| Communication | Query contracts; events |

### 3.6 Documents

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Store and link business evidence (BR-FR-026–027) |
| Responsibilities | Metadata, storage abstraction, links to entities, upload validation, access mediation |
| Non-responsibilities | Deciding who may see a task/contract/expense (parent module decides), content analysis |
| Use cases | Upload, download, list, link, archive |
| Domain concepts | Document, DocumentLink |
| APIs | `documents*` |
| Commands | UploadDocument, LinkDocument, ArchiveDocument |
| Queries | GetDocument(s), DownloadDocument |
| Business rules | Access derives from the parent entity; file validation (limits TBD); soft delete only |
| Authorization | Parent-entity authorization + document permission |
| Dependencies | Identity, Audit; **target-access contract** implemented by Operations, Contracts, CRM, Finance |
| Events | DocumentUploaded (audit) |
| Communication | Contracts interface (inversion of dependency) |

### 3.7 Finance

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Operational finance documents: bill clients, record payments, record expenses (BR-FR-030–041) |
| Responsibilities | Invoices and lines, invoice calculation, issue/cancel, payments and reversals, remaining balance, overdue detection, expense capture/categorization/status |
| Non-responsibilities | Journal entries, ledger, balances, trial balance, financial statements, report composition, AI |
| Use cases | Create/issue/cancel invoice, record/reverse payment, record expense, manage categories |
| Domain concepts | Invoice (root; owns InvoiceLine and Payment — Recommended), Expense (root), ExpenseCategory |
| APIs | `invoices*`, `invoices/{id}/payments`, `payments*`, `expenses*`, `expense-categories` |
| Commands | CreateInvoice, UpdateDraftInvoice, IssueInvoice, CancelInvoice, RecordPayment, ReversePayment, MarkOverdueInvoices (scheduled), RecordExpense, UpdateExpense, Approve/RejectExpense (TBD), Create/UpdateExpenseCategory |
| Queries | GetInvoice(s), GetInvoiceBalance, GetInvoicePayments, GetPayment(s), GetExpense(s), ReceivablesFacts, ExpenseHistory |
| Business rules | Subtotal + Tax − Discount = Total (BRU-02); Remaining = Total − Σ payments (BRU-03); payable states only; payment ≤ balance (BRP-06 Proposed); issued invoice not silently edited (BRP-07 Proposed) |
| Authorization | Finance (BRD); Management view; others TBD |
| Dependencies | CRM (client), Contracts (contract/service), Operations (billable facts, TBD trigger), Organization (expense context), Documents, Identity, Audit |
| Events | InvoiceCreated, InvoiceIssued, InvoiceStatusChanged, InvoiceCancelled, InvoiceOverdue, PaymentRecorded, PaymentReversed, ExpenseRecorded, ExpenseStatusChanged |
| Communication | Query contracts; events (Accounting handles in-transaction) |

### 3.8 Accounting

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | The authoritative financial record (BR-FR-042–050) |
| Responsibilities | Chart of accounts, journal entry lifecycle, balance validation, posting, ledger, account balances, trial balance, source traceability, entries from business events |
| Non-responsibilities | Invoice/payment/expense lifecycle, report composition, KPIs beyond ledger totals, AI |
| Use cases | Manage accounts, create/validate/post journal entries, reverse (Proposed), recognize business transactions, ledger/balance/trial balance |
| Domain concepts | Account (root), JournalEntry (root; owns lines), FiscalPeriod (conditional) |
| APIs | `accounts*`, `accounts/{id}/ledger`, `accounts/{id}/balance`, `journal-entries*` (validate/post/reverse) |
| Commands | CreateAccount, UpdateAccount, DeactivateAccount, CreateJournalEntry, UpdateDraftEntry, DeleteDraftEntry, ValidateJournalEntry, PostJournalEntry, ReverseJournalEntry (Proposed), RecognizeBusinessTransaction (internal, from events) |
| Queries | GetAccounts, GetJournalEntry/ies (by source), GetAccountLedger, GetAccountBalance, GetTrialBalance, AccountingTotals |
| Business rules | Σ Debit = Σ Credit (BRU-01); ≥2 lines, one-sided positive amounts, active accounts; posted entries immutable (**Proposed/TBD**, BRP-01); period closing (**TBD**) |
| Authorization | Finance (write), Management (view) |
| Dependencies | Finance (events only), Identity, Audit |
| Events | JournalEntryPosted, JournalEntryReversed |
| Communication | Consumes Finance events; query contract to Reporting/AI (via Reporting) |

### 3.9 Reporting

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Read-only management visibility (BR-FR-051–061, 075) |
| Responsibilities | Revenue, expenses, P&L, A/R, A/P (TBD), cash flow, trial balance report, financial/operational KPIs, role dashboards, async report runs, trusted context for AI |
| Non-responsibilities | Defining financial truth, ledger calculations, writing to any module |
| Use cases | Generate reports, view dashboards, export (TBD), provide FinancialContext |
| Domain concepts | None (read models); ReportRun (conditional) |
| APIs | `reports/*`, `dashboards/*` |
| Commands | RequestReportRun (async, conditional) |
| Queries | Get*Report, GetFinancialKpis, GetOperationalKpis, Get*Dashboard, FinancialContext |
| Business rules | Report figures equal accounting figures (AC-06, AC-17); A/R reconciled with ledger (Recommended) |
| Authorization | Management, Finance (financial); Manager (operational); Employee (own) |
| Dependencies | Accounting, Finance, Operations (read); CRM/Contracts lookups; Identity |
| Events | Optional cache invalidation from JournalEntryPosted |
| Communication | Query contracts only |

### 3.10 AI Intelligence

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Advisory explanation, anomaly detection, forecasting, summarization (BR-FR-062–067) |
| Responsibilities | Request orchestration, user-scope context request, provider call, response validation, anomaly flags, result delivery |
| Non-responsibilities | Computing or storing authoritative financial numbers, direct data access, changing any business data |
| Use cases | Financial analysis (Must), anomaly detection, cash-flow forecast, report summary (Should) |
| Domain concepts | AIRequest, AIResult (cond.), AnomalyFlag (cond.) |
| APIs | `ai/*`, anomaly review, job status |
| Commands | RequestFinancialAnalysis, RequestAnomalyDetection, RequestCashFlowForecast, RequestReportSummary, ReviewAnomalyFlag |
| Queries | GetAIResult, GetAnomalyFlags |
| Business rules | BRU-08/09/10 (no invented numbers, user scope, facts vs commentary) |
| Authorization | Management, Finance (BRD); Manager TBD |
| Dependencies | Reporting (FinancialContext), Finance (expense history), Identity, Audit |
| Events | AnomalyFlagged, AIAnalysisCompleted/Failed |
| Communication | Query contracts; background processing; events |

### 3.11 Notifications

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Persist and deliver notifications (BR-FR-068–070) |
| Responsibilities | Event→notification mapping (N-01…N-18), recipient resolution, payload authorization, persistence, read state, real-time push |
| Non-responsibilities | Deciding business events, business state, email/SMS (not defined) |
| Use cases | Receive events, create notifications, push, list, mark read |
| Domain concepts | Notification, UserNotification, NotificationPreference (cond.) |
| APIs | `notifications*`, real-time endpoint |
| Commands | MarkNotificationRead, MarkAllNotificationsRead; internal CreateNotification |
| Queries | GetNotifications |
| Business rules | Recipients authorized to see payload; persisted after the business transaction commits; failures never fail the business operation (AC-18) |
| Authorization | Each user: own notifications only |
| Dependencies | Identity (recipients/roles, read); consumes events from all business modules |
| Events | None business-relevant |
| Communication | Event consumption; real-time push |

### 3.12 Audit

| Aspect | Definition |
| --- | --- |
| Purpose / Capability | Accountability and traceability (BR-FR-072–073) |
| Responsibilities | Append-only audit records; search/review; no business logic |
| Non-responsibilities | Deciding what is business-valid, storing business data copies beyond change details |
| Use cases | Record audit entry, review audit log |
| Domain concepts | AuditLog |
| APIs | `audit-logs*` |
| Commands | WriteAuditRecord (internal) |
| Queries | GetAuditLogs, GetAuditLog |
| Business rules | Append-only; no secrets stored; reviewer roles TBD (OQ-17) |
| Authorization | TBD (Admin/Finance/Management per OQ-17) |
| Dependencies | Identity (authorization abstractions only) |
| Events | None |
| Communication | Write contract used by all modules' pipeline |

---

## 4. Module Boundaries

| Module | Owns | Reads (via contract) | Requests | Publishes | Consumes | Must Not Access |
| --- | --- | --- | --- | --- | --- | --- |
| Identity | Accounts, roles, permissions, tokens | Employee lookup | Audit write | UserDeactivated, PermissionsChanged | EmployeeDeactivated (TBC) | Employee tables, business data |
| Organization | Departments, employees | — | Audit write | EmployeeDeactivated | — | User/role data |
| CRM | Leads, opportunities, clients | — | Audit write | LeadQualified, OpportunityConverted, ClientCreated | — | Contract/invoice data |
| Contracts | Services, contracts, contracted services | Client lookup | Audit write | ContractCreated, ContractStatusChanged | — | Client internals, assignment/task data, invoices |
| Operations | Assignments, tasks, timesheets | Contract/service lookup, employee lookup | Document access registration, audit write | AssignmentCreated, TaskAssigned, TaskStatusChanged, TaskCompleted, AssignmentCompleted, deadline events | ContractStatusChanged, EmployeeDeactivated | Contract tables, invoices, ledger |
| Documents | Metadata, links | — | Target-access checks, audit write | DocumentUploaded | — | Parent entity tables |
| Finance | Invoices, payments, expenses, categories | Client, contract/service, billable facts, employee/department | Document linking, audit write | Invoice/Payment/Expense events | AssignmentCompleted (TBD) | Journal entries, ledger, operations tables |
| Accounting | Accounts, journal entries, ledger truth | — | Audit write | JournalEntryPosted/Reversed | Finance events | Invoice/payment/expense internals (uses event data only) |
| Reporting | ReportRun | Accounting totals/ledger, Finance facts, Operations facts, lookups | Audit (sensitive) | — | JournalEntryPosted (optional) | Writing anything; any module's tables |
| AI | AI requests/results/flags | FinancialContext, expense history | Audit write | AnomalyFlagged, AIAnalysisCompleted | — | Any table, any unscoped data, Accounting directly |
| Notifications | Notifications | Recipient/role resolution | — | — | Events from business modules | Business state of sources |
| Audit | Audit log | Authorization abstraction | — | — | — | All business data |

---

## 8. Data Ownership

| Data / Entity | Owning Module | Others Allowed To |
| --- | --- | --- |
| User, Role, Permission, UserRole, RolePermission, RefreshToken | Identity | Read (current user/permission contract) |
| Department, Employee | Organization | Read (lookup) |
| Lead, Opportunity | CRM | Read (Reporting, optional) |
| Client | CRM | Read (Contracts, Finance, Reporting) |
| CrmActivity | CRM | None |
| Service, Contract, ContractService | Contracts | Read (Operations, Finance, Reporting) |
| Assignment, Task, Timesheet, TaskStatusHistory | Operations | Read (Finance billable facts, Reporting, Manager views) |
| Document, DocumentLink | Documents | Read (via Documents contract by parent modules) |
| Invoice, InvoiceLine, Payment | Finance | Read (Reporting, AI via Reporting); Accounting uses event data only |
| Expense, ExpenseCategory | Finance | Read (Reporting, AI) |
| Account, JournalEntry, JournalEntryLine, FiscalPeriod | Accounting | Read (Reporting) |
| Ledger, Account Balance, Trial Balance | Accounting (derived views) | Read (Reporting) |
| Financial report, KPI values | Reporting (derived, not stored as truth) | Read (AI) |
| ReportRun | Reporting | Read (requester) |
| AIRequest, AIResult, AnomalyFlag | AI | Read (requester; Finance sees flags) |
| Notification, UserNotification, NotificationPreference | Notifications | Read (owner user only) |
| AuditLog | Audit | Read (authorized reviewers) |
| BackgroundJob | Platform (job processing) | Read (requester) |

**Rule:** exactly one owner per entity; "Read" always means through the owner's contract or query, never direct table access. **Journal entry reference on Finance records** is not stored by Finance; it is discoverable via the journal entry's source type + id (Recommended).

---

## 9. API → Module Mapping (provisional)

All routes prefixed `/api/v1/`. Command = state-changing; Query = read.

| Method | Endpoint | Module | Use Case | Command / Query |
| --- | --- | --- | --- | --- |
| POST | auth/login | Identity | Sign in | LoginCommand |
| POST | auth/refresh-token | Identity | Renew tokens | RefreshTokenCommand |
| POST | auth/logout | Identity | Sign out | LogoutCommand |
| POST/GET | users, users/{id} | Identity ⚑ | Create/read user (employee lookup from Organization) | CreateUserCommand / GetUserQuery |
| POST | users/{id}/deactivate | Identity | Deactivate account | DeactivateUserCommand |
| PUT | users/{id}/roles | Identity | Assign roles | AssignUserRolesCommand |
| GET/PUT | roles, roles/{id}/permissions, permissions | Identity | Role/permission management | GetRolesQuery / UpdateRolePermissionsCommand |
| POST/PUT/GET | departments, employees | Organization | Manage org data | Create/Update…Command, Get…Query |
| POST | employees/{id}/deactivate | Organization ⚑ | Deactivate employee (Identity reacts via event) | DeactivateEmployeeCommand |
| GET | employees/{id}/workload | **Operations** | Workload (route under employees, data owned by Operations) | GetEmployeeWorkloadQuery |
| POST/GET/PATCH | leads, leads/{id} | CRM | Lead CRUD-lite | CreateLead / GetLead(s) / UpdateLead |
| POST | leads/{id}/qualify, /disqualify | CRM | Qualification | QualifyLeadCommand, DisqualifyLeadCommand |
| POST | leads/{id}/opportunities | CRM | Opportunity from qualified lead | CreateOpportunityCommand |
| POST | opportunities/{id}/change-stage, /mark-won, /mark-lost | CRM | Opportunity lifecycle | Change/Mark…Command |
| POST | opportunities/{id}/convert-to-client | CRM | Conversion | ConvertOpportunityToClientCommand |
| POST/GET/PATCH | clients, clients/{id} | CRM | Client management | CreateClient / GetClient(s) / UpdateClient |
| POST | clients/{id}/deactivate | CRM | Client status | DeactivateClientCommand |
| POST/GET | crm-activities | CRM | Activity notes | RecordCrmActivityCommand / GetCrmActivitiesQuery |
| POST/PUT/GET | services | Contracts | Service catalog | Create/UpdateServiceCommand / GetServicesQuery |
| POST/GET/PATCH | contracts, contracts/{id} | Contracts ⚑ | Contract drafting (client from CRM) | CreateContractCommand / GetContractQuery |
| POST/DELETE | contracts/{id}/services | Contracts | Contracted services (draft only) | Add/RemoveContractServiceCommand |
| POST | contracts/{id}/activate, /suspend, /resume, /complete, /terminate | Contracts | Lifecycle | Activate/…ContractCommand |
| POST | assignments | Operations ⚑ | Create assignment from contracted service | CreateAssignmentCommand |
| GET | assignments, assignments/{id}, /progress | Operations | Manager monitoring | GetAssignments / GetAssignmentProgressQuery |
| PUT | assignments/{id}/manager | Operations | Reassign manager | ReassignManagerCommand |
| POST | assignments/{id}/complete, /cancel | Operations | Close assignment | Complete/CancelAssignmentCommand |
| POST | assignments/{id}/tasks | Operations | Create task | CreateTaskCommand |
| GET/PATCH | tasks, tasks/{id} | Operations | Task views/update | GetTasksQuery / UpdateTaskCommand |
| PUT | tasks/{id}/assignee | Operations | Assign employee | AssignTaskCommand |
| POST | tasks/{id}/status-changes, /complete | Operations | Status/complete | ChangeTaskStatusCommand, CompleteTaskCommand |
| POST/PATCH/GET | timesheets, /submit | Operations | Timesheet recording | RecordTimesheet / SubmitTimesheet |
| POST | timesheets/{id}/approve, /reject | Operations | **TBD** (OQ-02/03) | Approve/RejectTimesheetCommand |
| POST | documents (multipart) | Documents ⚑ | Upload and link (parent access via target-access) | UploadDocumentCommand |
| GET | documents, documents/{id}, /content | Documents ⚑ | List/download | GetDocument(s) / DownloadDocumentQuery |
| POST/DELETE | documents/{id}/links, documents/{id} | Documents | Link/archive (archive policy TBD) | LinkDocument / ArchiveDocument |
| POST/GET/PUT | invoices, invoices/{id} | Finance ⚑ | Invoice (references client, contract, billable facts) | CreateInvoiceCommand / GetInvoiceQuery / UpdateDraftInvoiceCommand |
| POST | invoices/{id}/issue, /cancel | Finance ⚑ | Issue (Accounting reacts in-transaction, per OQ-11) | IssueInvoiceCommand, CancelInvoiceCommand |
| GET | invoices/{id}/balance, /payments | Finance | Balance/payments | GetInvoiceBalanceQuery, GetInvoicePaymentsQuery |
| POST | invoices/{id}/payments | Finance ⚑ | Record payment (Accounting in same transaction) | RecordPaymentCommand |
| GET | payments, payments/{id} | Finance | Payment views | GetPayment(s)Query |
| POST | payments/{id}/reversals | Finance ⚑ | Reverse payment (Should) | ReversePaymentCommand |
| POST/GET/PUT | expenses, expenses/{id} | Finance ⚑ | Record/update expense (Accounting reacts) | RecordExpenseCommand / GetExpense(s) / UpdateExpenseCommand |
| POST | expenses/{id}/approve, /reject | Finance | **TBD** (OQ-02) | Approve/RejectExpenseCommand |
| GET/POST/PUT | expense-categories | Finance | Categories | GetExpenseCategories / Create/UpdateExpenseCategory |
| POST/PUT/GET | accounts, accounts/{id} | Accounting | Chart of accounts | Create/UpdateAccountCommand / GetAccounts |
| GET | accounts/{id}/ledger, /balance | Accounting | General ledger, balance | GetAccountLedgerQuery, GetAccountBalanceQuery |
| POST/PUT/DELETE | journal-entries, journal-entries/{id} | Accounting | Draft entries (delete = draft only) | CreateJournalEntry / UpdateDraftEntry / DeleteDraftEntry |
| GET | journal-entries, journal-entries/{id} | Accounting | View, by source | GetJournalEntry(ies)Query |
| POST | journal-entries/{id}/validate, /post | Accounting | Validate/post | ValidateJournalEntryCommand, PostJournalEntryCommand |
| POST | journal-entries/{id}/reverse | Accounting | **Proposed/TBD** (BRP-01) | ReverseJournalEntryCommand |
| GET | reports/revenue, /expenses, /profit-and-loss, /accounts-receivable, /cash-flow, /trial-balance | Reporting ⚑ | Financial reports from Accounting/Finance data | Get…ReportQuery |
| GET | reports/accounts-payable | Reporting | **TBD** (OQ-15) | GetAccountsPayableReportQuery |
| GET | reports/kpis/financial, /kpis/operational | Reporting ⚑ | KPIs | GetFinancialKpisQuery, GetOperationalKpisQuery |
| GET | dashboards/management, /finance, /manager, /employee | Reporting ⚑ | Role dashboards (aggregate several modules) | Get…DashboardQuery |
| GET | notifications | Notifications | Inbox | GetNotificationsQuery |
| PATCH/POST | notifications/{id}/read, notifications/read-all | Notifications | Read state | MarkNotificationRead / MarkAllRead |
| POST | ai/financial-analysis, /cash-flow-forecast, /expense-anomalies, /report-summary | AI ⚑ | Orchestrated AI (Reporting context, background job) | Request…Command |
| GET/POST | ai/anomalies, ai/anomalies/{id}/review | AI | Anomaly review | GetAnomalyFlagsQuery / ReviewAnomalyFlagCommand |
| GET | audit-logs, audit-logs/{id} | Audit | Audit review | GetAuditLogsQuery |
| GET | jobs, jobs/{id}, jobs/{id}/result | **TBD — Module Ownership** | Background job status/result. Candidates: AI + Reporting (each owns its job types) vs a platform capability. *Why unclear:* jobs are shared infrastructure, but results belong to the requesting module. *Recommendation:* platform exposes job status; result retrieval delegates to the owning module. | GetJobStatusQuery |

⚑ = **crosses module boundaries or needs orchestration** (reads another module's contract and/or reacts via events). All other endpoints are single-module.

---

## 10. Module Dependency Graph

```text
Identity ──► Organization
CRM ──► Identity
Contracts ──► CRM
Operations ──► Contracts, Organization
Finance ──► CRM, Contracts, Operations, Organization, Documents
Accounting ··(events)·· Finance
Reporting ──► Accounting, Finance, Operations
AI ──► Reporting, Finance
Notifications ··(consume events)·· all business modules
Everyone ──► Identity.Contracts, Audit.Contracts (shared services)
```

| Dependency | Why it exists |
| --- | --- |
| Identity → Organization | Create account for an existing employee |
| Contracts → CRM | Contract belongs to an active client |
| Operations → Contracts | Assignment originates from a contracted service on an Active contract |
| Operations → Organization | Assignee/manager must be Active employees |
| Finance → CRM / Contracts | Invoice belongs to a client and references contract/service |
| Finance → Operations | Billable work facts (trigger TBD, OQ-12) |
| Finance → Organization | Expense department context (optional) |
| Accounting ← Finance (events) | Journal entries need source transactions |
| Reporting → Accounting/Finance/Operations | Compose trusted figures and KPIs |
| AI → Reporting | Scoped, trusted context |
| AI → Finance | Expense history for anomaly detection |
| Notifications ← events | Recipients informed |

**Forbidden dependencies:** Finance → Accounting; Operations → Finance; CRM → Contracts; Organization → Identity; Accounting → Reporting/AI; any module → Notifications/Reporting/AI; Reporting/AI → writes to any module; AI → Accounting (direct); Documents → parent modules (compile-time).

---

## 11. Preventing Circular Dependencies

| Potential cycle | Cause | Why dangerous | Solution |
| --- | --- | --- | --- |
| Finance ↔ Accounting | Payment needs a journal entry; Accounting needs source data | Compile-time cycle; hidden coupling | Finance publishes events; Accounting consumes; **Finance has no reference to Accounting** |
| Operations ↔ Finance | Billing needs completed work; "mark work as billed" tempting in Operations | Cycle; Operations learns finance | Operations exposes billable *facts*; "billed" state is tracked in Finance (InvoiceLines reference task/timesheet ids) |
| Identity ↔ Organization | Account→employee and employee deactivation→account | Cycle in lifecycle | Identity reads Organization; Organization publishes EmployeeDeactivated; Identity consumes (TBC) |
| CRM ↔ Contracts | Client view wants contracts; contract needs client | Cycle | Contracts reads CRM; client summaries with contracts composed in Reporting/read queries, not CRM |
| Contracts ↔ Operations | "Cannot complete contract with open assignments" (not in SRS) | Cycle | If added: Operations reacts to ContractStatusChanged; completion guard via orchestrating command, **TBD** |
| Identity ↔ Audit | Identity writes audit; Audit endpoints need authorization | Cycle at implementation level | Depend only on each other's **Contracts** (leaf assemblies); Audit.Contracts uses plain user ids |
| Notifications ↔ everyone | Modules want to notify | Everything depends on one module | One-way: modules publish events; Notifications consumes |
| AI ↔ Reporting | Reporting showing AI insights on dashboard | Cycle | Dashboard "latest insights" read via AI query contract, **or** frontend composes; Reporting does not depend on AI (TBD which) |
| Documents ↔ parents | Documents needs parent access; parents need documents | Cycle | Inversion: parents implement Documents' target-access contract |

---

## 12. Module Communication

| Mechanism | Use when | Do NOT use when | FINORA example |
| --- | --- | --- | --- |
| **Direct application call (query contract)** | A module needs *information* or a *validation answer* from another | Mutating another module's data | Contracts asks CRM "is client active?" |
| **MediatR** | Dispatching a module's own commands/queries; in-process notifications | Cross-module data access shortcuts; domain logic; every method call | `RecordPaymentCommand` handled inside Finance |
| **Commands across modules** | Rare; only through the owner's public command contract when an orchestrated workflow needs it | When an event suffices | Avoid; orchestration inside the owner module instead |
| **Domain events** | A fact inside a module that others react to in the **same transaction** | Pure notifications | PaymentRecorded → Accounting posts entry (atomic) |
| **Application events (post-commit)** | Secondary effects that must not fail the operation | Anything that must be atomic | Notifications, anomaly check enqueue |
| **Integration events** | External systems must be informed | No external consumer exists | **Not needed** (documents define none) |
| **SignalR** | Pushing to connected clients | Module-to-module messaging | Notifications module pushes TaskAssigned |
| **Background processing** | Long-running or schedule-driven work | Financial postings | AI analysis, large reports, overdue scans |

---

## 13. MediatR / CQRS at Module Level

```text
API endpoint (module's API)
   ↓
Command / Query (owned by one module)
   ↓
MediatR
   ↓
Module handler (thin orchestration)
   ↓
Module business logic (Domain)
   ↓
Module data access (repository port → owner's schema)
```

- **Commands belong to the module that owns the business operation**; **queries belong to the module that owns the information**.
- Handlers **never bypass** module boundaries: needed information from another module comes through its query contract; needed reactions come through events.
- A module **never directly manipulates** another module's data, even through shared repositories.
- Cross-module queries are expressed as **interfaces in the owner's Contracts**, not as MediatR requests a caller constructs against another module's internals (the owner may implement them with MediatR internally).
- Commands run in one transaction; queries are read-only and scoped to the user.
- Not everything is a request: domain rules live in the Domain, not in handler chains.

---

## 14. Business Workflow Across Modules

| Business Step | Module | Owner (role) | Next Module | Trigger |
| --- | --- | --- | --- | --- |
| Lead | CRM | Sales | CRM | LeadQualified |
| Opportunity | CRM | Sales | CRM | MarkWon |
| Client | CRM | Sales | Contracts | OpportunityConverted / ClientCreated |
| Contract | Contracts | Sales | Contracts | ActivateContract |
| Service | Contracts | Sales / Management | Operations | ContractStatusChanged (Active) |
| Assignment | Operations | Management/Sales (OQ-13) | Operations | AssignmentCreated |
| Manager | Operations | Manager | Operations | Manager notified |
| Employee / Task | Operations | Manager → Employee | Operations | TaskAssigned |
| Documents / Timesheets | Documents / Operations | Employee | Finance | TaskCompleted / AssignmentCompleted / timesheet approval (TBD) |
| Invoice | Finance | Finance | Finance, Accounting | InvoiceIssued |
| Payment | Finance | Finance | Accounting | PaymentRecorded |
| Accounting | Accounting | Finance | Reporting | JournalEntryPosted |
| Financial Reports | Reporting | Management/Finance | AI | Report/analysis request |
| AI | AI | Management/Finance | — | Request, background completion |

Control moves forward by **events and data references (ids)**, never by one module editing another's records.

---

## 15. Financial Module Boundaries

| Module | Role | Authoritative For |
| --- | --- | --- |
| **Finance** | Operational documents: invoices, payments, expenses | Invoice lifecycle, invoice math, balances, payment records, expense records |
| **Accounting** | The books | Chart of accounts, journal entries, ledger, account balances, trial balance, financial statements' source |
| **Reporting** | Read composition | Nothing financial; arranges authoritative data |
| **AI** | Explanation | Nothing financial; produces commentary |

**Duplication prevention:** only Finance computes invoice totals/balances; only Accounting computes ledger/balance/trial balance; Reporting aggregates Accounting totals; AI receives the results. Where Finance shows an invoice balance and Accounting shows the receivable account, the **reconciliation check** (Recommended) detects divergence; if they differ, Accounting is the financial truth and the difference is treated as an integrity incident.

---

## 16. Accounting as Source of Truth

| Stage | Creates | Authoritative | Consumes |
| --- | --- | --- | --- |
| Invoice | Finance | Finance (document), Accounting (financial effect) | Accounting (event) |
| Payment | Finance | Finance (document), Accounting (financial effect) | Accounting (event) |
| Journal Entry | Accounting (from events or manual) | **Accounting** | Ledger |
| General Ledger | Accounting (derived from posted lines) | **Accounting** | Account balance |
| Account Balance | Accounting (derived) | **Accounting** | Trial balance, Reporting |
| Trial Balance | Accounting (derived) | **Accounting** | Reporting |
| Financial Reports | Reporting | Accounting figures | Dashboards, AI context |
| AI Analysis | AI | **Not authoritative** | User |

Journal entries generated from business events carry **source type + id** (traceability, BRU-06). Accounting policy for which events create entries and when (OQ-11) and period closing (OQ-19) are **TBD**.

---

## 17. Financial Business Rule Ownership

| Business Rule | Owning Module | Why |
| --- | --- | --- |
| Σ Debit = Σ Credit (BRU-01) | Accounting | Property of the journal entry aggregate |
| Subtotal + Tax − Discount = Total (BRU-02) | Finance | Invoice aggregate owns its lines and amounts |
| Remaining = Total − Σ payments (BRU-03) | Finance | Payments belong to the invoice; balance must be consistent with them |
| Payment ≤ remaining balance (BRP-06) | Finance — **Proposed / TBD** | Same aggregate |
| Issued invoice not silently edited (BRP-07) | Finance — **Proposed / TBD** | Invoice aggregate |
| Posted entries immutable; corrections by reversal (BRP-01) | Accounting — **Proposed / TBD** | Journal entry aggregate |
| Ledger/balances/trial balance derive from posted lines | Accounting | Single source of truth |
| Report = accounting figures (AC-06, AC-17) | Reporting (consumer duty) | Cannot redefine calculations |
| AI cannot invent numbers (BRU-08) | AI (validation) with Reporting (facts) | Backend supplies facts |
| AI respects user scope (BRU-09) | Identity (scope), enforced in AI orchestration and Reporting | Authorization belongs to Identity |
| Important operations auditable (BRU-11) | Audit (store), each module (declares) | Pipeline writes in-transaction |
| Overdue = past due with balance > 0 (BRP-08) | Finance — Proposed | Invoice state |
| Revenue recognition point (OQ-11) | Accounting policy — **TBD** | Determines posting events |

---

## 18. CRM Module Boundaries

| Concept | Inside CRM? | Reason |
| --- | --- | --- |
| Lead, Opportunity, Client | **Yes** | One pipeline; conversion happens in one transaction; one role (Sales) |
| CRM activities | **Yes** | Notes on pipeline entities (Should) |
| Contracts | **No** | Contract is the pivot between sales, delivery, and billing with its own lifecycle; keeping it inside CRM would force Operations and Finance to depend on the sales module |
| Services | **No** (Contracts & Services) | Catalog used by opportunities (interest), contracts, invoices |

**Alternative (acceptable fallback):** merge Contracts & Services into CRM (SRS §7 groups them). Trade-off: fewer modules but a larger module and wider downstream dependency. Not recommended.

---

## 19. Operations Module Boundaries

| Concept | Decision | Reason |
| --- | --- | --- |
| Assignments, Tasks | Together | Assignment progress derives from tasks; one workflow and role (Manager) |
| Timesheets | Together (Operations) | Effort belongs to tasks/assignments; approval rules TBD stay local |
| Services | Not in Operations (Contracts & Services) | Services are commercial definitions, referenced by assignments |
| Documents | **Separate module** | Attach to tasks, contracts, clients, expenses; cross-cutting access rules |

---

## 20. Finance Module Boundaries

| Concept | Decision | Reason |
| --- | --- | --- |
| Invoices + Payments | Same aggregate/sub-area ("Billing") | BRU-03 and payment limits need consistent invoice state under concurrency |
| Expenses | Same module, separate sub-area | Same actor (Finance), same downstream (Accounting), different aggregate |
| Accounting | **Separate module** | Authoritative books with their own invariants; avoids a giant "Finance" module; matches ADR-006 |

Internally Finance keeps **Billing** and **Expenses** as separate folders so either can become its own module later if size demands.

---

## 21. Reporting Module

- **Consumes:** Accounting totals/ledger/trial balance; Finance receivable facts; Operations KPIs; lookups from CRM/Contracts.
- **Owns financial truth?** No. It composes and presents.
- **Reports:** Revenue, Expenses, P&L, A/R, A/P (TBD), Cash Flow, Trial Balance, Financial and Operational KPIs.
- **Interaction with Accounting:** only Accounting's query contract (AccountingTotals, Ledger, TrialBalance); no formulas that differ from accounting.
- **Dashboards:** composed from the same report/KPI queries per role (Management, Finance, Manager, Employee); data scope applied per user.
- **Async:** large report runs as background jobs (ReportRun, conditional).
- **Open:** whether read projections (instead of query contracts) are needed for performance (TBD).

---

## 22. AI Module

```text
User → Authorization → User Scope → Permitted Data (Reporting/Finance contracts)
→ Financial/KPI Calculation (backend) → Structured AI Context → AI Model (TBD provider)
→ Response Validation → Answer (facts + commentary)
```

| Aspect | Definition |
| --- | --- |
| Responsibilities | Orchestrate requests, request scoped context, call provider through a port, validate output, manage anomaly flags, notify on completion |
| Non-responsibilities | Own or compute authoritative figures, read data directly, write business data, bypass authorization |
| Data it can consume | Reporting's FinancialContext; Finance expense history; only within the requester's scope |
| Authorization | Permission to use AI + analysis type; scope captured at request and re-applied at execution |
| Accounting interaction | **Indirect only** (via Reporting) |
| Reporting interaction | Consumer of FinancialContext |
| Security | Minimum necessary data to provider; provider terms and pseudonymization TBD (OQ-07); no tools/function access |
| Hallucination protection | Facts block + commentary separation; numeric validation; refusal on insufficient data; forecasts labeled estimates |
| Data leakage protection | Scoped context; no restricted-data existence disclosure; sanitized output; prompt-injection treatment of data as untrusted |

---

## 23. Notifications Module

- **What creates notifications:** application events from business modules (N-01…N-18).
- **Persistence vs delivery (separated):**
  1. *Persistence:* Notification + UserNotification created after the business transaction commits (read/unread, type, related entity).
  2. *Real-time delivery:* push through SignalR to connected users, derived groups only.
- **Recipients:** resolved by rules (assignee, assignment manager, Finance role, etc.); unspecified recipients are TBD.
- **Offline:** persisted notifications retrieved via REST on reconnect; no email/SMS channel (not defined).
- **Non-persisted:** transient dashboard-refresh signals.
- **Failure:** never fails the originating operation.

---

## 24. Audit Module

- **Audited actions (SRS-AUD-002):** login/security events, permission changes, contract changes, invoice/payment/expense operations, journal entry operations, financial corrections, AI requests.
- **Who generates records:** every module through the shared pipeline behavior (in the command's transaction); Identity records login events itself.
- **Owner of audit data:** Audit module (append-only). Business modules do not write the table directly.
- **Who can read:** TBD (OQ-17).
- **Financial traceability:** audit records carry related financial references (invoice, payment, journal entry ids) plus the journal entries' source references.
- **No business logic:** Audit stores facts; it never decides validity.

---

## 25. Cross-Module Workflows

**WF-A Client → Contract → Service**

- Start: Contracts (CreateContract). Participants: Contracts, CRM (client lookup), Audit.
- Sequence: validate client Active → create Draft → add contracted services → activate.
- Commands: CreateContract, AddContractService, ActivateContract. Events: ContractCreated, ContractStatusChanged.
- Data passed: clientId, serviceIds, terms. Transaction: each command atomic within Contracts.
- Failure: client inactive/invalid transition → business error; no partial contract.

**WF-B Service → Assignment → Task**

- Start: Operations (CreateAssignment). Participants: Operations, Contracts (lookup), Organization (lookup).
- Sequence: validate Active contract/service → create assignment with manager → manager creates/assigns tasks.
- Commands: CreateAssignment, CreateTask, AssignTask. Events: AssignmentCreated, TaskAssigned.
- Data: contractServiceId, employeeIds. Transaction: per command within Operations. Failure: inactive employee/contract state → rejection; notifications retried independently.

**WF-C Task → Timesheet → Invoice**

- Start: Operations (completion/approval) then Finance (CreateInvoice). Participants: Operations, Finance, Contracts, CRM.
- Sequence: tasks completed / time approved → Finance reads billable facts (trigger TBD) → creates invoice lines referencing task/timesheet ids.
- Commands: CompleteTask, SubmitTimesheet, CreateInvoice. Events: AssignmentCompleted (TBD consumer).
- Transaction: separate (Operations then Finance); Finance records references only. Failure: disputed work → invoice held (TBD).

**WF-D Invoice → Payment → Accounting**

- Start: Finance (RecordPayment). Participants: Finance, Accounting, Audit; Notifications after commit.
- Sequence: load invoice → validate payable state/amount → persist payment, update balance/status → domain event → Accounting creates and posts journal entry → audit → commit → post-commit events.
- Commands: RecordPayment (and internal RecognizeBusinessTransaction). Events: PaymentRecorded, JournalEntryPosted.
- Data: invoiceId, amount, date, method, source reference. **Transaction: single atomic unit across Finance, Accounting, Audit.**
- Failure: Accounting rejection (e.g., inactive account, closed period TBD) rolls back everything; concurrency conflict → retry; duplicate request → idempotent result.

**WF-E Accounting → Reporting**

- Start: Reporting query. Participants: Reporting, Accounting, Finance.
- Sequence: request report → Reporting queries Accounting totals (and Finance facts for A/R) → composes under user scope.
- Transaction: none (read-only). Failure: large report → background run; failure notification to requester.

**WF-F Reporting → AI Analysis**

- Start: AI (RequestFinancialAnalysis). Participants: AI, Reporting, Identity, Notifications.
- Sequence: authorize → job → scope → Reporting builds FinancialContext → provider → validate → store/return → notify.
- Commands: RequestFinancialAnalysis. Events: AIAnalysisCompleted/Failed.
- Transaction: request record + job creation atomic; analysis itself is non-transactional and read-only. Failure: provider error → job Failed, user notified, no fabricated output.

**WF-G Permission change → session revocation → notification**

- Start: Identity (AssignUserRoles). Participants: Identity, Audit, Notifications.
- Atomic: role change + refresh token revocation + audit. Post-commit: notify affected user/Admin.

---

## 26. Aggregate / Ownership Analysis

| Concept | Aggregate Root | Owned Concepts | Key Invariants | Transaction Boundary |
| --- | --- | --- | --- | --- |
| Client | Client | Contact details | Unique identity; no delete with history | One client; conversion also updates Opportunity inside CRM |
| Opportunity | Opportunity | Stage history | Valid stage transitions; Won requires value | One opportunity |
| Contract | Contract | ContractService items | ≥1 service to activate; dates; valid transitions | One contract with its services |
| Assignment | Assignment | — (Tasks are separate roots referencing it) | Active contract at creation; one manager; completion needs tasks done (domain service within Operations) | One assignment |
| Task | Task | Status history | Single assignee; valid transitions | One task |
| **Invoice** | Invoice | InvoiceLines, **Payments** (Recommended) | BRU-02, BRU-03, payment limits, state rules | One invoice (single concurrency token protects balance) |
| Expense | Expense | — | Amount > 0, category required | One expense |
| **JournalEntry** | JournalEntry | JournalEntryLines | BRU-01, ≥2 lines, immutability after posting (Proposed) | One entry (+ audit) |
| Account | Account | — | Unique code, no cycles, inactive blocks new lines | One account |
| User / Role | User, Role | UserRole, RolePermission, RefreshToken | One account per employee; last Admin protected | One aggregate + audit |

*Note:* Payment as part of Invoice is a **Recommended** modeling choice; DB Requirements list Payment as its own entity (still its own table). Cross-aggregate effects go through events inside the same module or across modules; one command should change one aggregate except for the documented in-module conversion and in-transaction Accounting reaction.

---

## 27. Module Internal Structure

**Standard template (CRM, Contracts, Operations):**

```text
Module
├── Contracts            (public: query interfaces, DTOs, event definitions)
├── Domain
│   ├── Entities / Aggregates
│   ├── ValueObjects
│   ├── DomainServices
│   └── DomainEvents
├── Application
│   ├── Commands + Handlers + Validators
│   ├── Queries  + Handlers
│   ├── EventHandlers (reactions to other modules' events)
│   └── DTOs
├── Infrastructure
│   └── Persistence (module-owned configuration/schema)
└── Api (endpoints)
```

**Adaptations**

| Module | Difference |
| --- | --- |
| Identity | Infrastructure includes identity-framework adapter and token issuing; Domain small |
| Organization, Audit | Minimal Domain; Audit has write-only contract |
| Documents | Infrastructure adds storage adapter (provider TBD); Contracts include target-access interface |
| Finance | Two sub-areas: `Billing` (Invoice, Payment) and `Expenses`, each with Domain/Application slices; one Contracts assembly |
| Accounting | Domain is rich (JournalEntry, Account, posting rules); Application includes event handlers for Finance events |
| Reporting | **No Domain aggregates**; Application holds query/read models; Infrastructure holds read queries over owner contracts |
| AI | Application holds orchestration and validators; Infrastructure holds provider adapter |
| Notifications | Application holds event→notification mapping; Infrastructure holds real-time delivery adapter |

---

## 28. Module Isolation Rules

| # | Rule |
| --- | --- |
| 1 | A module owns its business rules and data; others may not redefine them. |
| 2 | A module must not directly modify another module's data; it requests through the owner's contract or reacts to events. |
| 3 | Cross-module reads use the owner's query contract; cross-module reactions use events; no direct table access or shared repositories. |
| 4 | Modules reference only other modules' **Contracts**, never their Domain, Application, or Infrastructure. |
| 5 | Accounting data is written only by Accounting (manual entries and event-driven postings). |
| 6 | Finance has no dependency on Accounting; Accounting depends on Finance events only. |
| 7 | Reporting never becomes a second source of financial truth and never writes. |
| 8 | AI never owns or computes authoritative financial numbers and never accesses data outside the user's scope. |
| 9 | Circular dependencies are forbidden (§11); violations fail architecture tests. |
| 10 | Shared kernel contains no business logic. |
| 11 | Authorization is checked in every module's commands and queries; scope filters live with the data owner. |
| 12 | Events are used only for documented reactions; no events for plain reads. |
| 13 | Cross-module database references are identifiers only; no cross-module navigation properties (Recommended). |
| 14 | Notifications and Audit are consumers/recorders; they contain no business decisions. |

---

## 29. Module Dependency Matrix

Reading: **row module → column module**. *Direct* = calls the other's public contract/interface; *Read* = query contract; *Event* = consumes events published by the column module; *None*. "D" in Identity and Audit columns means **Direct (shared service: current user/permissions; audit write)**.

| Module | Identity | Organization | CRM | Contracts | Operations | Documents | Finance | Accounting | Reporting | AI | Notifications | Audit |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Identity | - | Read, Event | None | None | None | None | None | None | None | None | None | Direct |
| Organization | Direct | - | None | None | None | None | None | None | None | None | None | Direct |
| CRM | Direct | None | - | None | None | None | None | None | None | None | None | Direct |
| Contracts | Direct | None | Read | - | None | None | None | None | None | None | None | Direct |
| Operations | Direct | Read, Event | None | Read, Event | - | Direct (access contract) | None | None | None | None | None | Direct |
| Documents | Direct | None | None | None | None | - | None | None | None | None | None | Direct |
| Finance | Direct | Read | Read | Read | Read, Event (TBD) | Direct | - | None | None | None | None | Direct |
| Accounting | Direct | None | None | None | None | None | Event | - | None | None | None | Direct |
| Reporting | Direct | None | Read (lookup) | Read (lookup) | Read | None | Read | Read | - | None | None | Direct |
| AI | Direct | None | None | None | None | None | Read | None | Read | - | None | Direct |
| Notifications | Read | None | Event | Event | Event | None | Event | Event | None | Event | - | None |
| Audit | Direct (authorization abstractions) | None | None | None | None | None | None | None | None | None | None | - |

*Justifications:* Operations→Documents is the access contract Operations implements; Finance→Documents links receipts; Reporting→CRM/Contracts lookups are for names/filters only; Notifications→Identity resolves recipients/roles; AI→Accounting is **None** by design.

---

## 30. Module Architecture Diagrams

### Diagram 1 — FINORA Module Map

```mermaid
flowchart LR
  subgraph Supporting
    IDN["Identity and Access"]
    ORG["Organization"]
    DOC["Documents"]
    AUD["Audit"]
    NOT["Notifications"]
  end
  subgraph Core["Core business"]
    CRM["CRM"]
    CON["Contracts and Services"]
    OPS["Operations"]
    FIN["Finance (Billing + Expenses)"]
    ACC["Accounting"]
  end
  subgraph Insight
    REP["Reporting"]
    AI["AI Intelligence"]
  end
  CRM --> CON --> OPS --> FIN --> ACC --> REP --> AI
```

### Diagram 2 — Module Dependency Diagram

```mermaid
flowchart TB
  IDN["Identity"] --> ORG["Organization"]
  CON["Contracts"] --> CRM["CRM"]
  OPS["Operations"] --> CON
  OPS --> ORG
  FIN["Finance"] --> CRM
  FIN --> CON
  FIN --> OPS
  FIN --> ORG
  FIN --> DOC["Documents"]
  OPS --> DOC
  ACC["Accounting"] -.->|"consumes events"| FIN
  REP["Reporting"] --> ACC
  REP --> FIN
  REP --> OPS
  AI["AI"] --> REP
  AI --> FIN
  NOT["Notifications"] -.->|"consumes events"| OPS
  NOT -.-> FIN
  NOT -.-> ACC
  NOT -.-> CON
  NOT -.-> AI
```

### Diagram 3 — Business Workflow Across Modules

```mermaid
flowchart LR
  subgraph CRM
    L["Lead"] --> O["Opportunity"] --> C["Client"]
  end
  subgraph Contracts
    CT["Contract"] --> S["Service"]
  end
  subgraph Operations
    A["Assignment"] --> M["Manager"] --> E["Employee"] --> T["Task"] --> D["Documents / Timesheets"]
  end
  subgraph Finance
    I["Invoice"] --> P["Payment"]
  end
  subgraph Accounting
    J["Journal Entry / Ledger / Balances"]
  end
  subgraph Reporting
    R["Financial Reports"]
  end
  subgraph AI
    AN["AI Analysis"]
  end
  C --> CT
  S --> A
  D --> I
  P --> J
  J --> R --> AN
```

### Diagram 4 — Financial Module Flow

```mermaid
flowchart LR
  FIN["Finance: Invoice, Payment, Expense"] -->|"events, same transaction"| ACC["Accounting: Journal Entry, Ledger, Balance, Trial Balance"]
  ACC -->|"query contract"| REP["Reporting: reports and dashboards"]
  FIN -->|"query contract: receivable facts"| REP
  REP -->|"FinancialContext"| AI["AI: advisory commentary"]
```

### Diagram 5 — Cross-Module Communication

```mermaid
flowchart TB
  API["API endpoint"] --> MED["MediatR: command or query of the owning module"]
  MED --> H["Module handler and domain logic"]
  H -->|"query contract"| OTHER["Other module Contracts (read)"]
  H -->|"domain event, in-transaction"| ACC["Accounting handler"]
  H -->|"application event, after commit"| NOT["Notifications"]
  NOT -->|"persist then push"| SIG["SignalR to clients"]
  H -->|"enqueue"| JOB["Background processing: AI, large reports, schedules"]
  JOB --> MED
```

---

## 31. API Traceability (by module; endpoint rows in §9)

| Module | API Endpoint Family (provisional) | Business Capability | SRS Requirement |
| --- | --- | --- | --- |
| Identity | `auth/*`, `users`, `roles`, `permissions` | Access control | SRS-FR-001–008, SRS-AUTH-*, SRS-AUTHZ-* |
| Organization | `departments`, `employees` | Organization | SRS-FR-009–011 |
| CRM | `leads`, `opportunities`, `clients`, `crm-activities` | Pipeline | SRS-FR-012–019 |
| Contracts | `contracts`, `services` | Commercial agreement | SRS-FR-020–024 |
| Operations | `assignments`, `tasks`, `timesheets`, workload | Delivery | SRS-FR-025–032, 035–036 |
| Documents | `documents` | Evidence | SRS-FR-033–034, SRS-DOC-\* |
| Finance | `invoices`, `payments`, `expenses`, `expense-categories` | Billing and costs | SRS-FR-037–050 |
| Accounting | `accounts`, `journal-entries`, ledger/balance | Financial truth | SRS-FR-051–059 |
| Reporting | `reports/*`, `dashboards/*` | Visibility | SRS-FR-060–070, 084 |
| AI | `ai/*` | Financial intelligence | SRS-FR-071–076 |
| Notifications | `notifications`, real-time endpoint | Awareness | SRS-FR-077–079 |
| Audit | `audit-logs` | Accountability | SRS-FR-081–082 |
| Platform/TBD | `jobs*` | Background status | SRS-FR-083 (**TBD — Module Ownership**) |

---

## 32. Database Traceability (logical ownership only)

| Module | Entity / Table | Ownership | Purpose |
| --- | --- | --- | --- |
| Identity | User, Role, Permission, UserRole, RolePermission, RefreshToken | Owned | Access control |
| Organization | Department, Employee | Owned | Structure and people |
| CRM | Lead, Opportunity, Client, CrmActivity | Owned | Pipeline |
| Contracts | Service, Contract, ContractService | Owned | Commercial terms |
| Operations | Assignment, Task, Timesheet; TaskStatusHistory (conditional) | Owned | Delivery |
| Documents | Document, DocumentLink | Owned | Evidence |
| Finance | Invoice, InvoiceLine, Payment, ExpenseCategory, Expense | Owned | Billing and costs |
| Accounting | Account, JournalEntry, JournalEntryLine; FiscalPeriod (conditional) | Owned | Books |
| Accounting | Ledger, Account Balance, Trial Balance | Derived (not tables by default) | Financial views |
| Reporting | ReportRun (conditional) | Owned | Async report results |
| AI | AIRequest; AIResult, AnomalyFlag (conditional) | Owned | AI audit/results/flags |
| Notifications | Notification, UserNotification; NotificationPreference (conditional) | Owned | Inbox and preferences |
| Audit | AuditLog | Owned | Accountability |
| Platform | BackgroundJob | Platform-owned | Job tracking (**TBD** storage) |

---

## 33. Architectural Risks (module level)

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Too many modules (12) for a small team | Overhead, slow delivery | Finance merged; thin modules (Audit, Notifications, Organization) stay minimal; shared structure template |
| Module too large (Finance, Operations) | Complex code | Internal sub-areas (Billing/Expenses); extract later if needed |
| Weak boundaries | Hidden coupling | Contracts-only references, architecture tests, no shared repositories |
| Circular dependencies | Build failure, coupling | §11 solutions; dependency rules enforced |
| Shared database access | Cross-module data manipulation | Owner-only writes; identifier-only references; no cross-module navigation |
| Accounting inconsistency | Wrong books | In-transaction posting; single rule owners; reconciliation checks |
| Reporting duplication | Conflicting numbers | Reporting consumes Accounting totals only |
| AI unauthorized data | Breach | Scope resolved before context; AI reads only via Reporting/Finance contracts |
| Excessive events | Untraceable flow | Events only from §14 list; no events for reads |
| Excessive MediatR | Indirection | Used for use cases; not for domain logic or data shortcuts |
| In-transaction Accounting reaction blocks payments | Operational friction | Decide accounting policy early (OQ-11); clear error mapping |
| Documents access delegation complexity | Inconsistent access | One standard access contract; tests per parent type |
| Overengineering | Delay | Optional items marked (outbox, per-module DbContext, read projections) |
| Tight coupling Contracts→CRM | Rework if merged | Documented fallback (§18) |

---

## 34. Confirmed vs Recommended vs TBD

### Confirmed (documents)

- Modular Monolith direction, Clean Architecture, MediatR/CQRS-style separation, SignalR for real-time, AI services (brief/SRS).
- Accounting is the trusted financial source; AI is advisory and scope-bound (BRU-04, 08–10).
- Financial rules BRU-01–03 and the lifecycle CRM → … → AI.
- Business roles and the business areas A–U (BRD §6); audit scope (SRS-AUD-002).
- Commands change state; queries do not (SRS-CQRS-002).
- Internal chat and external integrations are out of scope.

### Recommended (not stated in documents)

1. 12 modules as listed; Billing + Expenses inside Finance.
2. Contracts & Services separate from CRM; Documents separate from Operations.
3. Contracts-only inter-module references with architecture tests.
4. Finance never references Accounting; Accounting consumes Finance events in-transaction.
5. Invoice aggregate includes payments.
6. Documents authorize through target-access contracts implemented by parent modules.
7. AI reaches data only through Reporting (and Finance expense history).
8. "Billed" state tracked in Finance, not Operations.
9. Journal entry reference discoverable via source reference rather than stored in Finance.
10. Job status endpoint exposed by a platform capability.

### TBD

| ID | Decision | Depends On |
| --- | --- | --- |
| MQ-01 | Final API Specification (not available here) | §9/§31 mapping |
| MQ-02 | Revenue recognition point and account mapping (OQ-11) | Accounting event handlers, Finance events |
| MQ-03 | Posted-entry immutability/reversal (OQ-10) | Accounting domain, `reverse` operation |
| MQ-04 | Fiscal periods and closing (OQ-19) | Accounting aggregates |
| MQ-05 | Billable-work trigger and billing basis (OQ-12) | Operations→Finance contract |
| MQ-06 | Approval workflows (OQ-02) | Contracts, Finance (expenses), Operations (timesheets) |
| MQ-07 | Who creates assignments (OQ-13) | Operations authorization |
| MQ-08 | Permission catalog and data scope per role | Authorization per module |
| MQ-09 | Whether employee deactivation auto-deactivates user | Identity↔Organization events |
| MQ-10 | Dashboard "AI insights" composition (Reporting vs frontend) | Reporting↔AI dependency |
| MQ-11 | Read projections vs query contracts for Reporting | Performance design |
| MQ-12 | Job status ownership (§9) | `jobs*` mapping |
| MQ-13 | Audit review roles/retention (OQ-17) | Audit authorization |
| MQ-14 | Overpayment policy | Finance invariants |
| MQ-15 | Whether Contracts merge into CRM | Module count |

---

## 35. Final Module Architecture Summary

**Final Module List (12):** Identity & Access · Organization · CRM · Contracts & Services · Operations · Documents · Finance · Accounting · Reporting · AI Intelligence · Notifications · Audit.

**Primary Ownership:** Identity (accounts, roles) · Organization (employees) · CRM (pipeline, clients) · Contracts (contracts, services) · Operations (assignments, tasks, timesheets) · Documents (files) · Finance (invoices, payments, expenses) · Accounting (books) · Reporting (views) · AI (analysis requests/flags) · Notifications (inbox) · Audit (history).

**Critical Boundaries:** Finance ≠ Accounting; Reporting and AI are read-only consumers; Documents never decides access; Operations never knows about invoicing; modules talk only through Contracts and events.

**Dependency Direction:** Identity/Organization → CRM → Contracts → Operations → Finance → (events) Accounting → Reporting → AI; Notifications and Audit are one-way consumers/recorders.

**Financial Source of Truth:** **Accounting.** Finance owns operational documents and invoice math; Reporting and AI never own financial truth.

**AI Boundary:** AI may request trusted, scoped context and produce commentary; it may not compute authoritative figures, read data directly, write data, or access Accounting directly.

**Communication Strategy:**

| Need | Mechanism |
| --- | --- |
| Ask another module for information | Query contract (direct call) |
| Dispatch a module's own use case | MediatR command/query |
| Atomic reaction (payment → journal) | Domain event, in-transaction |
| Secondary effect (notification) | Application event, post-commit |
| Push to client | SignalR (Notifications only) |
| Long-running/scheduled work | Background processing |
| External system notification | Integration events — not needed |
