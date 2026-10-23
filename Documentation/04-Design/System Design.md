# FINORA — System Design

| Item | Value |
|---|---|
| Version | 1.0 (Draft) |
| Date | 21 October 2026 |
| Source documents | BRD, SRS, Database Requirements, Module Architecture, System Architecture, API Specification (all v1.0) |
| Authority order | SRS → API Specification → Database Requirements → BRD |
| Companion files | `FINORA-Consistency-and-Gap-Register.md` (CG-xx / DR-xx / RK-xx IDs), `FINORA-Implementation-Guide.md` (next stage) |

**Status labels:** **Confirmed** (in the source documents) · **Recommended** (this design's proposal) · **Requires Approval** (an open decision, see the register) · **TBD** (undecided in the sources).

**How this document relates to the others.** It does not repeat the six source documents. It joins them into one design, applies the reconciliations in the register, and adds implementation guidance. Where this document chooses between two conflicting sources, the register item is cited and the choice is marked **Requires Approval**.

---

## 1. Executive Overview

**What FINORA does.** FINORA is the backend of an AI-assisted ERP for a financial-services company (accounting, consulting, tax, audit). It connects sales, delivery, billing, and bookkeeping into one traceable flow: Lead → Opportunity → Client → Contract → Contracted Service → Assignment → Task → Documents/Timesheets → Invoice → Payment → Journal Entry → Ledger → Reports → Dashboards → AI analysis.

**Problem solved.** Sales, delivery, and finance information is scattered, so work goes unbilled, books are slow and hard to verify, and managers lack timely visibility (BRD §4). FINORA keeps one chain of records and makes accounting the trusted source for reports and AI.

**Users (BRD §8).** Admin, CEO/Management, Finance, HR, Sales, Manager, Employee. Clients do not log in (OQ-01).

**Proposed architecture.** A **modular monolith** with **Clean Architecture**: one ASP.NET Core API, one SQL Server database, MediatR for use cases, SignalR for notifications, a hosted background worker, and an AI provider behind an interface. Angular is the planned frontend (a team decision, not in the source documents, CG-30).

**Major decisions** (details in §17): modular monolith; four projects with module folders; accounting posting inside the payment transaction through an Accounting handler; Invoice aggregate owns payments; optimistic concurrency with a `version` field; idempotency keys on financial commands; persisted notifications plus SignalR push; AI read-only through Reporting.

**How the five-person team uses this.** Read §4–§6 once, agree on the items in register Part D, then follow the Implementation Guide (module ownership, roadmap, sprint 1).

---

## 2. System Scope and Boundaries

### 2.1 In scope (SRS §1, BRD §9)
Identity and access; organization and employees; CRM (leads, opportunities, clients, activities); services and contracts; assignments and tasks; documents; timesheets (applicability TBD); invoices and payments; expenses; accounting core (chart of accounts, journal entries, ledger, balances, trial balance); reports, dashboards, KPIs; AI financial analysis, anomaly detection, forecasting, summarization; persisted and real-time notifications; audit trail; background jobs.

### 2.2 Out of scope (BRD §29, SRS §1)
Payroll and leave; inventory and procurement; bank or payment-gateway integration; tax-filing integration; customer portal (TBD); internal chat and video; multi-company and multi-currency; mobile-native apps; legacy-data migration; AI taking financial actions. **Accounts Payable** is a Should-Have report whose data model is undefined (OQ-15), so it is **not** a confirmed feature.

### 2.3 Actors and external systems

| Actor / system | Role |
|---|---|
| Admin, Management, Finance, HR, Sales, Manager, Employee | Internal users with the access defined in BRD §8 (fine-grained matrix TBD) |
| AI provider | External; receives scoped, minimal, pre-calculated context. Provider and model **TBD** |
| File storage | Behind `IFileStorage`. Provider **TBD** |
| SQL Server | System of record |
| Not present | Email/SMS, banks, tax authorities, customer portal |

### 2.4 User-facing capabilities vs internal processes
**User-facing:** all REST endpoints (E001–E201) and the notification hub. **Internal:** overdue-invoice detection, outbox dispatch, job execution, deadline scans, audit writing, event handling (SRS-FR-044, 080, 081).

### 2.5 Constraints
Accounting is the source of financial truth; AI is advisory; every operation is authorized; financial operations are atomic and audited; small team and fixed timeline (BRD C-07, C-08); TBD policies cannot be treated as final (C-09).

---

## 3. End-to-End Business Workflows

### 3.1 The four financial moments (do not confuse them)

| Moment | What happens | Accounting effect | Atomic with |
|---|---|---|---|
| **Create invoice (draft)** | Invoice and lines saved, totals computed by the backend | None | Audit |
| **Issue invoice** | Draft becomes Issued, locked against edits | Receivable entry **only if** policy says "at issue" (**TBD**, DR-04) | Audit, journal entry (if any) |
| **Record payment** | Payment saved, balance and status updated | Cash/receivable entry per policy (**TBD** mapping) | Audit, journal entry, idempotency record |
| **Post journal entry** | Draft entry becomes Posted and enters the ledger | This is the moment the ledger changes | Audit |

Generated entries (from issue/payment/expense) are created and posted in the same transaction as their cause (CG-03). Manual entries are Draft until Finance posts them.

### 3.2 Workflow summaries
Format: **Initiator · Preconditions · Steps (module) · Data · Rules/Events · Failures · Authorization · Outcome.**

**W1 Lead management** — *Sales* · none · create lead (CRM) → contact → qualify or disqualify · Lead · valid transitions, reason on disqualify; `LeadQualified` · duplicate lead (409), invalid transition (422) · Sales; ownership scope TBD · Qualified lead (E034–E041)

**W2 Opportunity qualification and conversion** — *Sales* · lead Qualified · create opportunity → stage → win/lose → convert (CRM) · Opportunity, Client · only Won converts; duplicate check; `OpportunityConverted`, `ClientCreated` · not Won (422), already converted (409) · Sales · Client with origin link (E043–E050)

**W3 Client management** — *Sales* · client exists · update, deactivate, activate · Client · no delete with history (E057 → 409) · Sales (Finance view) · Single client record (E051–E057)

**W4 Contract and contracted services** — *Sales* · active client · draft contract → add services → activate/suspend/resume/complete/terminate (Contracts) · Contract, ContractService · ≥1 service to activate, dates valid; `ContractStatusChanged` (N-12), audited · invalid transition, stale version (409) · Sales, Management · Active contract (E061–E082)

**W5 Assignment and task execution** — *Management/Manager* · contract Active · create assignment → assign manager → create tasks → assign → status changes → complete (Operations) · Assignment, Task, status history · BRP-03/04, one assignee, completion needs tasks closed; `AssignmentCreated`, `TaskAssigned`, `TaskCompleted`, `AssignmentCompleted` · inactive employee (422), contract suspended (422) · Manager, Employee (own) · Completed work (E083–E100)

**W6 Document management** — *Employee/Manager/Finance* · parent entity accessible · upload → list → download (Documents) · Document, DocumentLink · parent authorization, file validation (limits TBD) · invalid file (400/422), no access (403/404) · parent-derived · Evidence stored (E101–E108)

**W7 Timesheets** — *Employee* · task assigned to employee; applicability TBD · record → submit → review (Operations) · Timesheet · hours > 0, no future date; approval workflow TBD · invalid hours (422) · Employee own, Manager review · Approved time (E109–E115)

**W8 Invoice creation and issuance** — *Finance* · client and contract/service reference · create draft → edit lines → issue (Finance) · Invoice, InvoiceLine · BRU-02, immutable after issue; `InvoiceCreated`, `InvoiceIssued`; idempotency required · wrong totals rejected (400), edit after issue (422) · Finance · Issued invoice (E116–E129)

**W9 Payment recording and reversal** — *Finance* · invoice Issued/PartiallyPaid/Overdue · record payment (Finance) → journal entry (Accounting) → notify · Payment, JournalEntry · BRU-03, BRP-06, idempotency, concurrency; `PaymentReceived` · exceeds balance (422), duplicate key replays, conflict (409) · Finance · Updated balance (E130–E134)

**W10 Expense management** — *Finance* · category active · record → optional approval (TBD) → accounting recognition · Expense · amount > 0, category required; `ExpenseRecorded`, anomaly check queued · invalid category (422) · Finance · Recorded cost (E135–E145)

**W11 Journal entries and posting** — *Finance* · accounts active · create draft → validate → post → reverse if needed (Accounting) · JournalEntry, lines · BRU-01, posted immutable (Proposed), idempotent post · unbalanced (422), edit posted (409) · Finance · Ledger updated (E146–E168)

**W12 Reports and dashboards** — *Management/Finance* · posted data exists · request report/dashboard (Reporting) · none stored · reports equal ledger (AC-06/17) · period invalid (400) · per report · Authorized view (E170–E183)

**W13 AI analysis and anomaly detection** — *Management/Finance* · permission · submit request → job → scoped context → provider → validation → result (AI) · AIRequest, result · BRU-08/09/10 · provider failure → job Failed, N-17 · Management, Finance · Facts + commentary (E195–E201)

**W14 Notifications, audit, background processing** — *System* · event committed · create notification → push → user reads; audit written in transaction; jobs run in worker · Notification, AuditLog, BackgroundJob · notification failure never fails the business operation · own notifications only; audit roles TBD · Timely awareness, traceability (E184–E194)

### 3.3 Lead-to-client conversion

```mermaid
sequenceDiagram
  autonumber
  participant U as Sales user (Angular)
  participant A as API
  participant P as Pipeline
  participant C as CRM handler
  participant DB as SQL Server
  U->>A: GET /opportunities/{id}/client-matches
  A-->>U: matching clients (may be empty)
  U->>A: POST /opportunities/{id}/convert-to-client
  A->>P: ConvertOpportunityToClient
  P->>P: authorize, validate
  P->>DB: begin transaction
  P->>C: handle
  C->>C: opportunity Won? not converted? duplicate check
  C->>DB: create or link Client, mark opportunity converted
  P->>DB: write audit, commit
  P-->>U: 201 {clientId, clientCreated}
  Note over P: after commit: OpportunityConverted, ClientCreated
```
*Purpose:* shows that conversion is one atomic CRM operation with a duplicate check before it.

### 3.4 Contract-to-task workflow

```mermaid
flowchart LR
  A["Contract Active (Contracts)"] --> B["Create assignment from contracted service (Operations)"]
  B --> C["Assign manager"]
  C --> D["Create tasks"]
  D --> E["Assign employee"]
  E --> F["Status changes / documents / timesheets"]
  F --> G["Complete assignment"]
  G --> H["Billable-ready flag (Finance reads, trigger TBD)"]
```
*Purpose:* shows which module owns each step and where control passes to Finance.

### 3.5 Invoice, payment, and accounting sequence

```mermaid
sequenceDiagram
  autonumber
  participant F as Finance user
  participant A as API
  participant P as Pipeline
  participant H as RecordPayment handler (Finance)
  participant I as Invoice aggregate
  participant AC as Accounting handler
  participant DB as SQL Server
  F->>A: POST /invoices/{id}/payments + Idempotency-Key
  A->>P: RecordPaymentCommand
  P->>P: authorize, validate, idempotency lookup
  P->>DB: begin transaction
  P->>H: handle
  H->>DB: load invoice (with version)
  H->>I: RecordPayment(amount)
  I-->>H: payment, balance, status (or rule violation)
  H-->>P: PaymentRecorded domain event
  P->>AC: dispatch in-transaction
  AC->>DB: create and post balanced journal entry (source = payment)
  P->>DB: audit, idempotency result, outbox rows, commit
  P-->>F: 201 payment + invoice balance
  Note over P: after commit: notifications N-08, N-09, N-11
```
*Purpose:* shows the atomic unit (payment + balance + journal entry + audit) and that notifications run only after commit.

---

## 4. System Architecture

### 4.1 System context
```mermaid
flowchart LR
  U["Internal users"] -->|"HTTPS + JWT; WebSocket"| FE["Angular frontend"]
  FE -->|"REST /api/v1; SignalR"| API["FINORA backend"]
  API --> DB[("SQL Server")]
  API -->|"scoped context"| AI["AI provider (TBD)"]
  API --> FS["File storage (TBD)"]
```
*Purpose:* the system's boundary. Only the AI provider and file storage are external, and both are replaceable.

### 4.2 Containers and components
```mermaid
flowchart TB
  subgraph Host["ASP.NET Core process"]
    REST["REST controllers (thin)"]
    HUB["SignalR hub /hubs/notifications"]
    APP["Application: MediatR pipeline + handlers"]
    DOM["Domain: aggregates and rules"]
    INF["Infrastructure: EF Core, Identity, AI client, storage"]
    WRK["Hosted worker: jobs, schedules, outbox"]
  end
  FE["Angular"] --> REST
  FE --> HUB
  REST --> APP --> DOM
  APP --> INF
  WRK --> APP
  INF --> DB[("SQL Server")]
  INF --> AI["AI provider"]
  INF --> FS["File storage"]
```
*Purpose:* one deployable process with API, hub, and worker. No microservices (ADR-01).

### 4.3 Layer dependency direction
```mermaid
flowchart LR
  API["API"] --> APP["Application"]
  APP --> DOM["Domain"]
  INF["Infrastructure"] --> APP
  INF --> DOM
  API -.->|"composition root only"| INF
```
*Purpose:* dependencies point inward. Domain depends on nothing.

### 4.4 Module dependency map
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
  ACC["Accounting"] -.->|"consumes Finance events"| FIN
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
*Purpose:* the allowed dependencies from Module Architecture §9. Every module also uses the shared `Identity.Abstractions` and `Audit.Abstractions`. **Forbidden:** Finance → Accounting, Operations → Finance, Reporting → AI, AI → Accounting.

### 4.5 Frontend and database interaction
- Angular calls only the REST API and the hub. It never reads the database.
- All DB access is through EF Core in Infrastructure. Writes load aggregates; reads project directly to DTOs.
- Background work runs in the same process, using the same Application services (no duplicated business logic).

---

## 5. Clean Architecture and Backend Structure

### 5.1 Layer responsibilities

| Layer | Contains | Must not |
|---|---|---|
| **Domain** | Aggregates, value objects (`Money`), invariants, domain events, domain services | Reference EF Core, ASP.NET, MediatR, SignalR, HTTP |
| **Application** | Commands, queries, handlers, validators, pipeline behaviors, authorization policies, DTOs, ports (`IFileStorage`, `IAiProvider`, `IClock`…) | Reference EF Core types, ASP.NET types |
| **Infrastructure** | `DbContext`, configurations, migrations, Identity, token issuing, AI/storage adapters, SignalR sender, worker, outbox, idempotency store | Hold business rules |
| **API** | Controllers, request/response models, middleware, hub, DI composition | Business logic, direct `DbContext` use |

### 5.2 Recommended solution structure (CG-01, Requires Approval)

```text
FINORA.sln
├── src
│   ├── FINORA.Domain
│   │   ├── SharedKernel/            (AggregateRoot, Money, IDomainEvent, DomainException)
│   │   └── Modules/
│   │       ├── Identity/  Organization/  Crm/  Contracts/  Operations/
│   │       ├── Documents/  Finance/ (Billing, Expenses)  Accounting/
│   │       └── Notifications/  Ai/  Audit/
│   ├── FINORA.Application
│   │   ├── Common/ (Behaviors, Security, Results, Abstractions)
│   │   └── Modules/<Module>/
│   │       ├── Abstractions/        (public: query interfaces, DTOs, events)
│   │       ├── Commands/  Queries/  EventHandlers/  Validators/
│   ├── FINORA.Infrastructure
│   │   ├── Persistence/ (FinoraDbContext, Configurations/<Module>, Migrations)
│   │   ├── Identity/  Storage/  Ai/  Realtime/  Jobs/  Outbox/  Idempotency/
│   └── FINORA.Api
│       ├── Controllers/V1/<Module>/
│       ├── Hubs/  Middleware/  Configuration/
└── tests
    ├── FINORA.UnitTests/  FINORA.IntegrationTests/  FINORA.ArchitectureTests/
```

**Trade-off.** Four projects keep the build simple for five students. Per-module projects give stronger compile-time isolation but add ceremony. The upgrade path is to move a module folder into its own project later.

### 5.3 Where things belong

| Concern | Location |
|---|---|
| MediatR handlers | `Application/Modules/<Module>/Commands|Queries` |
| Repositories | Only where an aggregate needs loading rules (`Invoice`, `JournalEntry`, `Contract`). **No generic repository.** Queries use `DbContext` projections directly through an `IFinoraReadContext` abstraction |
| Validation | Structural: FluentValidation in Application. Business invariants: Domain. DB constraints as the last line |
| Transactions | `TransactionBehavior` in the pipeline (commands only) |
| Business events | Raised by aggregates (Domain); dispatched by the unit of work (in-transaction) or the outbox (after commit) |
| Module boundaries | Architecture tests: a module may use another module only through its `Abstractions` namespace |
| Dependency injection | One `AddFinora*` extension per layer; module-specific registrations grouped per module |
| Configuration/secrets | `appsettings` per environment; user-secrets in development; environment variables or a secret store in production; nothing sensitive in Git |

---

## 6. Module Design

Full responsibilities are in Module Architecture §3. This table adds implementation-facing information. **Endpoints use API Specification IDs.**

| Module | Aggregates / key concepts | Endpoints | Publishes | Consumes | Prerequisites | Key tests |
|---|---|---|---|---|---|---|
| **Identity & Access** | User, Role, Permission, RefreshToken | E001–E020 | `UserDeactivated`, `PermissionsChanged` | `EmployeeDeactivated` (TBC) | Organization lookup | TS-SEC-01…05 |
| **Organization** | Department, Employee | E021–E032 | `EmployeeDeactivated` | — | Identity foundation | Deactivation with open tasks (E033 served by Operations) |
| **CRM** | Lead, Opportunity, Client, CrmActivity | E034–E060 | `LeadQualified`, `OpportunityConverted`, `ClientCreated` | — | Identity | TS-CRM-01 |
| **Contracts & Services** | Service, Contract (+ContractedService) | E061–E082 (E076 served by Audit) | `ContractCreated`, `ContractStatusChanged` | — | CRM | TS-CON-01 |
| **Operations** | Assignment, Task, Timesheet, status history | E083–E100, E033, E109–E115 | `AssignmentCreated`, `TaskAssigned`, `TaskStatusChanged`, `TaskCompleted`, `AssignmentCompleted`, deadline events | `ContractStatusChanged`, `EmployeeDeactivated` | Contracts, Organization | TS-OPS-01…03 |
| **Documents** | Document, DocumentLink | E101–E108 | `DocumentUploaded` | — | Parent access providers | TS-DOC-01 |
| **Finance** | Invoice (+Lines, +Payments), Expense, ExpenseCategory | E116–E128, E130–E145 | Invoice/Payment/Expense events | `AssignmentCompleted` (TBD) | CRM, Contracts, Operations | TS-FIN-01…08 |
| **Accounting** | Account, JournalEntry (+Lines), FiscalPeriod (cond.) | E129, E146–E168 | `JournalEntryPosted/Reversed` | Finance events | Chart seed, policy (DR-04) | TS-ACC-01…05 |
| **Reporting** | Query models, ReportRun (cond.) | E169–E183 | — | `JournalEntryPosted` (cache) | Accounting, Finance, Operations | TS-RPT-01 |
| **AI Intelligence** | AIRequest, result, AnomalyFlag (cond.) | E195–E201 | `AnomalyFlagged`, `AIAnalysisCompleted` | — | Reporting, job platform | TS-AI-01…03 |
| **Notifications** | Notification, UserNotification | E184–E188 | — | Events from all modules | Identity, hub | TS-RT-01, 02 |
| **Audit** | AuditLog | E076, E189–E190 | — | — | Identity abstractions | TS-AUD-01 |
| **Platform** | BackgroundJob, Idempotency, Outbox | E191–E194, E202–E205 | — | — | Persistence | TS-BG-01 |

**Rules for working across modules**
- Ownership means **writing**; reading another module's data goes through its `Abstractions` query interface.
- Reactions use events; questions use query interfaces.
- No shared repositories; no cross-module navigation properties; foreign keys between modules are allowed at the database level, but code holds ids only.
- Single database, single `DbContext` (Recommended, **Requires Approval**), configuration split by module folder.

---

## 7. Database and Data Ownership Design

Source: Database Requirements. The diagrams are conceptual and show key columns only. Every cardinality below is from the DB Requirements; unresolved ones are marked TBD.

### 7.1 Identity, Organization
```mermaid
erDiagram
  DEPARTMENT ||--o{ EMPLOYEE : contains
  EMPLOYEE ||--o| USER : "may have account"
  USER ||--o{ USER_ROLE : has
  ROLE ||--o{ USER_ROLE : assigned
  ROLE ||--o{ ROLE_PERMISSION : grants
  PERMISSION ||--o{ ROLE_PERMISSION : in
  USER ||--o{ REFRESH_TOKEN : owns
  DEPARTMENT { guid Id PK  string Name  guid ParentId  string Status }
  EMPLOYEE { guid Id PK  string Code  string WorkEmail  guid DepartmentId FK  string Status }
  USER { guid Id PK  string Login  string Status  guid EmployeeId FK }
```

### 7.2 CRM, Contracts
```mermaid
erDiagram
  LEAD ||--o{ OPPORTUNITY : "qualifies into (1:0..1 or 1:N, TBD)"
  OPPORTUNITY ||--o| CLIENT : "converts to"
  CLIENT ||--o{ CONTRACT : signs
  CONTRACT ||--|{ CONTRACT_SERVICE : contains
  SERVICE ||--o{ CONTRACT_SERVICE : "instantiated as"
  LEAD ||--o{ CRM_ACTIVITY : notes
  CONTRACT { guid Id PK  string Number  guid ClientId FK  string Status  date StartDate  date EndDate }
  CONTRACT_SERVICE { guid Id PK  guid ContractId FK  guid ServiceId FK  decimal Price  string Status }
```

### 7.3 Operations, Documents, Timesheets
```mermaid
erDiagram
  CONTRACT_SERVICE ||--o{ ASSIGNMENT : "delivered via"
  EMPLOYEE ||--o{ ASSIGNMENT : "manages"
  ASSIGNMENT ||--o{ TASK : breaks_into
  EMPLOYEE ||--o{ TASK : "assigned to"
  TASK ||--o{ TASK_STATUS_HISTORY : records
  TASK ||--o{ TIMESHEET : effort
  DOCUMENT ||--o{ DOCUMENT_LINK : "attached through"
  TASK { guid Id PK  guid AssignmentId FK  string Status  string Priority  date Deadline  guid AssigneeId FK }
  DOCUMENT_LINK { guid DocumentId FK  string EntityType  guid EntityId }
```

### 7.4 Billing, Payments, Expenses
```mermaid
erDiagram
  CLIENT ||--o{ INVOICE : billed
  CONTRACT ||--o{ INVOICE : references
  INVOICE ||--|{ INVOICE_LINE : has
  INVOICE ||--o{ PAYMENT : receives
  PAYMENT ||--o| PAYMENT : "reversal of"
  EXPENSE_CATEGORY ||--o{ EXPENSE : classifies
  INVOICE { guid Id PK  string Number  guid ClientId FK  string Status  decimal Subtotal  decimal Tax  decimal Discount  decimal Total  date DueDate  bytes Version }
  PAYMENT { guid Id PK  guid InvoiceId FK  decimal Amount  date PaymentDate  string Status }
  EXPENSE { guid Id PK  decimal Amount  date ExpenseDate  guid CategoryId FK  string Status }
```
*Open item CG-23:* the API also sends `contractedServiceId` and `assignmentId` on the invoice header; the DB Requirements link them only through lines.

### 7.5 Accounting
```mermaid
erDiagram
  ACCOUNT ||--o{ ACCOUNT : parent
  ACCOUNT ||--o{ JOURNAL_ENTRY_LINE : "posted to"
  JOURNAL_ENTRY ||--|{ JOURNAL_ENTRY_LINE : has
  JOURNAL_ENTRY ||--o| JOURNAL_ENTRY : "reverses"
  JOURNAL_ENTRY { guid Id PK  string Number  date EntryDate  string Status  string SourceType  guid SourceId  bytes Version }
  JOURNAL_ENTRY_LINE { guid Id PK  guid EntryId FK  guid AccountId FK  decimal Debit  decimal Credit }
```
The ledger, account balance, and trial balance are **derived from Posted lines**, not tables (DB §3.11).

### 7.6 Notifications, Audit, AI, Platform
```mermaid
erDiagram
  NOTIFICATION ||--o{ USER_NOTIFICATION : "delivered as"
  USER ||--o{ USER_NOTIFICATION : receives
  USER ||--o{ AUDIT_LOG : performs
  USER ||--o{ AI_REQUEST : requests
  AI_REQUEST ||--o| AI_RESULT : produces
  USER ||--o{ BACKGROUND_JOB : requests
  AUDIT_LOG { guid Id PK  datetime Timestamp  guid UserId  string Action  string EntityType  guid EntityId  string FinancialRefType  guid FinancialRefId }
```

### 7.7 Constraints, integrity, and decisions

| Topic | Design |
|---|---|
| Keys | GUID primary keys (Recommended); cross-module references by id |
| Uniqueness | Login, employee code/email, role name, permission code, service code, contract/invoice/account/entry numbers, (User,Role), (Role,Permission), (Notification,User), idempotency key per user+operation |
| Status values | Enforced by the Domain and by check constraints |
| Money | `decimal(19,4)` (Recommended, DR-02); never float |
| Invoice integrity | Total = Subtotal + Tax − Discount; Discount ≤ Subtotal + Tax; stored and validated |
| Payment integrity | Σ valid payments ≤ Total (Proposed, BRP-06) |
| Journal integrity | Σ debit = Σ credit at posting; one-sided positive lines; posted immutable (**Proposed**, BRP-01) |
| Deletion | Business records are deactivated, cancelled, or reversed; documents are soft-deleted; Draft journal entries may be deleted |
| Audit fields | CreatedAt/By on all; UpdatedAt/By and a `version` (`rowversion`) on invoices, payments (via invoice), contracts, tasks, journal entries, accounts, expenses |
| Derived data | Remaining balance, account balance, trial balance, KPIs, progress are **calculated**; invoice totals are stored for issued invoices (legal fixity) |
| Indexing | As DB §12: invoices by status/client/due date, tasks by assignee+status+deadline, journal lines by account+date (posted), notifications by user+read, audit by entity/user/date |
| Retention | **TBD** (financial, audit, documents, notifications, AI results) |
| Sensitive data | Passwords hashed; tokens stored as hashes; AI receives minimal data; no secrets in logs |
| Migrations | EF Core migrations in Infrastructure; one migration per pull request; reviewed by the tech lead |
| Unresolved | Fiscal periods, multi-currency, polymorphic vs dedicated links (DM-OQ-20), account flags for cash/receivable (CG-27), tax model |

---

## 8. API and Frontend Integration

### 8.1 Baseline
The **API Specification is the contract** (E001–E205, `/api/v1`, one hub). This design does not change its routes, DTOs, status codes, or semantics.

### 8.2 Module-to-API mapping

| Module | Endpoint IDs | Main user workflows |
|---|---|---|
| Identity | E001–E020 | Login, profile, user and role admin |
| Organization | E021–E032 | Departments, employees |
| CRM | E034–E060 | W1–W3 |
| Contracts | E061–E075, E077–E082 | W4 |
| Operations | E033, E083–E100, E109–E115 | W5, W7 |
| Documents | E101–E108 | W6 |
| Finance | E116–E128, E130–E145 | W8–W10 |
| Accounting | E129, E146–E168 | W11 |
| Reporting | E169–E183 | W12 |
| Notifications | E184–E188 | W14 |
| Audit | E076, E189–E190 | W14 |
| Platform | E191–E194, E202–E205 | W13, W14 |
| AI | E195–E201 | W13 |
| SignalR hub | `/hubs/notifications` | W14 |

Routes whose **data owner differs from their URL** (CG-16 to CG-22): E033 → Operations, E076 → Audit, E129 → Accounting, E169 → Reporting, E099/E100 → Operations.

### 8.3 Conventions the Angular app must follow

| Topic | Rule (API §5–§10) |
|---|---|
| Envelope | `{data, message, pagination, correlationId}`; errors `{error:{code, message, details[], correlationId}}` |
| Auth | `Authorization: Bearer`; refresh via E002; logout E003; `GET /auth/me` for UX hints only (server authoritative) |
| Concurrency | Read the `version` field and send it back on updates; on 409 `CONCURRENCY_CONFLICT`, reload and retry. Mechanism is **Requires Approval** (DR-09) |
| Idempotency | Generate an `Idempotency-Key` when the user opens the payment/issue/post action; **reuse the same key on retries**; a new action gets a new key |
| Backend-controlled fields | Never send totals, balances, status, numbers; the API rejects them with 400 |
| Pagination | `page`, `pageSize`, `sortBy`, `sortDirection`, `search`; default/maximum sizes **TBD** (20/100 recommended) |
| File upload | `multipart/form-data`; show server validation errors; type and size limits TBD |
| Correlation | Show `correlationId` on error dialogs so support can find the log |
| Contracts | Generate a typed TypeScript client from the OpenAPI document (E205) in CI |
| Breaking changes | Additive changes allowed in `v1`; breaking changes need `v2` or a coordinated release; API changes are pull requests that update the OpenAPI file and the Specification |
| TBD preserved | Permission matrix, token lifetimes, concurrency transport, money wire format, rate limits, report export |

### 8.4 Angular integration pieces (Recommended)
HTTP interceptor for the bearer token with **single-flight refresh**; error interceptor mapping `error.code`; route guards driven by `/auth/me` permissions (UI only); idempotency helper; SignalR service with `accessTokenFactory` and reconnect recovery through E184; shared pagination and filter components.

---

## 9. Authentication, Authorization, and Security

| Concept | Meaning in FINORA |
|---|---|
| **Role** | One of seven business roles (BRD §8) |
| **Permission** | A named right such as `Invoices.Issue` (API Specification names; catalog **TBD**, DR-05) |
| **Data scope** | Which records the user may touch (self, own team, own records, company-wide; rules **TBD**, DR-06) |

An operation is allowed only if **role/permission** and **data scope** both pass, evaluated server-side in the Application pipeline (SRS-AUTHZ-007).

**Controls**
- **JWT** short-lived access token with identity and role claims; **refresh token** opaque, hashed at rest, single-use, rotated; reuse revokes the family (SRS-AUTH-004). Lifetimes **TBD** (DR-10).
- Permissions are read from the database per request (with a short cache invalidated by `PermissionChanged`), so changes apply immediately.
- Failure mapping: 401 unauthenticated, 403 forbidden, 404 hiding out-of-scope existence.
- Passwords hashed by ASP.NET Identity; policy and reset **TBD** (SRS-TBD-02).
- Sensitive operations are always audited: post/reverse entry, record/reverse payment, cancel/credit invoice, role/permission change, contract status change, AI request.
- Secrets in user-secrets or environment variables; HTTPS only; rate limiting stricter on `/auth/*` (values TBD); no tokens, passwords, or full financial payloads in logs.
- File uploads: type allow-list, size limit, content check, executable rejection; scanning TBD.

**Security checklist (code review and testing)**
- [ ] Every endpoint has an authorization attribute and a pipeline permission check.
- [ ] Every list query applies a data scope.
- [ ] No endpoint returns domain entities.
- [ ] Backend-controlled fields are rejected on input.
- [ ] Financial commands require an idempotency key and a version.
- [ ] Audit entries exist for each sensitive operation.
- [ ] No secrets or tokens in logs, errors, or Git.
- [ ] 401, 403, and 404-for-hidden behavior has an integration test.
- [ ] AI endpoints use the caller's scope; no AI endpoint mutates data.

---

## 10. SignalR and Real-Time Notifications

**Purpose.** Push the notification catalog (N-01…N-18) to connected users. REST remains the channel for retrieval and every state change. There is **no chat** (out of scope).

| Aspect | Design |
|---|---|
| Hub | One hub, `/hubs/notifications` (Recommended path) |
| Authentication | Same JWT; browsers pass it as `access_token` on the connection request; never logged |
| Targeting | By user id; optional per-role groups derived server-side; clients cannot join groups |
| Messages | `ReceiveNotification`; `TaskStatusUpdated` (Should); `DashboardRefreshRequested` (Could, signal only) |
| Persistence | Persisted types: N-01…N-15, N-17, N-18. **Transient:** dashboard refresh. Persisted first, pushed after commit |
| Offline | Notifications stay in the database; on reconnect the client calls E184 (`isRead=false` / `createdFrom`) and de-duplicates by id |
| Token expiry | Server closes the connection; client refreshes the token and reconnects |
| Failure | Push failure is logged; the business transaction is never affected (AC-18) |
| Scale-out | Single instance first; a backplane is **TBD** (SRS-TBD-13) |

```mermaid
sequenceDiagram
  autonumber
  participant BM as Finance (payment committed)
  participant OB as Outbox dispatcher
  participant NH as Notification handler
  participant DB as SQL Server
  participant HUB as SignalR hub
  participant U as Finance user (Angular)
  BM->>OB: PaymentRecorded (outbox row written in the payment transaction)
  OB->>NH: after commit
  NH->>NH: resolve recipients, authorize payload
  NH->>DB: persist Notification + UserNotification
  NH->>HUB: send to user or role group
  HUB-->>U: ReceiveNotification (if connected)
  U->>DB: later: GET /notifications, POST /notifications/{id}/read
```

---

## 11. Background Processing and Application Events

### 11.1 Choosing a mechanism

| Mechanism | Use for | Not for |
|---|---|---|
| MediatR request | A module's own command or query | Cross-module data shortcuts |
| In-transaction domain event | Atomic reactions (payment → journal entry; assignment progress) | Anything that may fail independently |
| After-commit application event | Notifications, push, job enqueue, cache invalidation | Anything that must be atomic |
| Scheduled job | Overdue detection, deadline scans, cleanup | User-driven work |
| Background job | AI analysis, large reports, forecasting, anomaly detection | Financial posting (never async) |

### 11.2 Processes

| Process | Trigger | Steps | Persistence | Retry / idempotency | User-visible status |
|---|---|---|---|---|---|
| Overdue detection (SRS-FR-044) | Daily schedule (time TBD) | Find Issued/PartiallyPaid invoices past due with balance > 0 → set Overdue → event | Invoice status | Safe to re-run (status already Overdue) | Notification N-10 |
| Deadline scan (SRS-OPS-005) | Schedule | Find tasks near/past deadline → events | None | Unique notification per task+type+day | N-04, N-05 |
| Notification delivery | After commit | Persist → push | Notification rows | Retry with backoff; unique per event+recipient | Inbox |
| AI analysis, anomaly, forecast, summary | `POST /ai/*` returns 202 | Job → scope → context → provider → validate → result | `BackgroundJob`, result | Limited retries on transient errors | E192, E200, N-17 |
| Large report | `POST /reports/generate` | Job → query → result | Job + result | Same | E192, E193 |
| Outbox dispatch | Timer | Read pending rows → publish | `OutboxMessage` | At-least-once; handlers idempotent | None |

### 11.3 The outbox question
Publishing events before commit would notify users about changes that later roll back. Options: (a) publish after commit in memory, which can lose events on a crash; (b) a **small outbox**, which writes the event row in the same transaction and dispatches after commit. **Recommended:** (b), limited to application events (notifications and job enqueue). In-transaction handlers do not need it. **Requires Approval** (CG-05).

### 11.4 Worker framework
A `BackgroundService` polling a SQL-backed job table is the recommended start. Hangfire or Quartz stay possible behind `IBackgroundJobScheduler` (SRS-TBD-12).

---

## 12. AI Intelligence Design

**Principle.** AI explains trusted numbers. It never creates, changes, or posts anything.

| Aspect | Design |
|---|---|
| Workflows | Financial analysis (Must); anomaly detection, cash-flow forecast, report summary (Should) |
| Data sources | Reporting's financial context (posted ledger, reports, KPIs) and Finance expense history, within the requester's scope |
| Context assembly | Authorize → resolve scope → read via Reporting/Finance abstractions → backend calculations → typed context (labelled facts, period, source reference) |
| Authorization | Checked before any data is read; scope stored with the job and re-applied at execution |
| Lifecycle | `POST /ai/*` → 202 + job → worker → `AIRequest` recorded → provider call → validation → result stored → N-17 |
| Failure | Provider timeout/error → job Failed with `errorSummary`; no partial result; ERP unaffected |
| Validation | Every number in commentary must match a context value or be marked an estimate; failures are rejected or flagged (policy **TBD**) |
| Minimization | Aggregates and needed fields only; pseudonymization policy **TBD** (OQ-07) |
| Audit | Every request audited (user, type, scope summary, time) |
| Frontend | Show **Calculated Facts** and **AI Commentary** in separate, labelled areas; forecasts labelled as estimates |

```mermaid
sequenceDiagram
  autonumber
  participant U as Management user
  participant API as API
  participant J as Job worker
  participant R as Reporting (context)
  participant P as AI provider
  U->>API: POST /ai/financial-analysis
  API->>API: authorize, validate, create job, audit
  API-->>U: 202 {jobId}
  J->>R: build context under the requester's scope
  R-->>J: facts (backend-calculated)
  J->>P: structured prompt (data delimited, no tools)
  P-->>J: structured output
  J->>J: numeric and structure validation
  J->>J: store result, mark job Succeeded
  J-->>U: notification N-17
  U->>API: GET /ai/jobs/{id}/result
  API-->>U: facts + commentary + validation
```
**Hallucination protection** (Recommended): the backend renders facts; model output carries only references and commentary. **Injection protection:** free text and data fields are untrusted and delimited; the model has no tools. **Provider choice, retention, and pricing are undecided**; develop against a **fake provider** first (DR-17).

---

## 13. Reporting and Dashboard Design

All reports are **read-only**, computed from **posted** accounting data (AR from invoices/payments reconciled to the receivable account).

| Report / KPI | Purpose | Source | Owner module | Calculation | Mode | Formula status |
|---|---|---|---|---|---|---|
| Revenue (E170) | Income by period/client/service | Ledger revenue accounts | Reporting over Accounting | Sum posted revenue lines | On demand; async via E179 if large | Account classification needs the chart (DR-04) |
| Expenses (E171) | Cost view | Ledger expense accounts | Reporting over Accounting | Sum posted expense lines | Same | Same |
| P&L (E172) | Profitability | Ledger | Reporting | Revenue − expenses | Same | Defined by SRS |
| Accounts Receivable (E173) | Collections | Invoices + payments, reconciled to receivable account | Reporting over Finance + Accounting | Open balances; aging | On demand | Aging buckets **TBD** |
| Accounts Payable (E174) | Obligations | — | — | — | — | **TBD, no data model** |
| Cash Flow (E175) | Liquidity | Cash/bank ledger accounts | Reporting | Inflow, outflow, net | On demand | Method **TBD**; cash accounts need flags (CG-27) |
| Trial Balance (E168, E176) | Integrity | Ledger | Accounting query | Debit and credit balances | On demand | Defined |
| Financial KPIs (E177) | Health | Reports above | Reporting | Totals; rates | On demand | Rate formulas (for example collection rate) **TBD** |
| Operational KPIs (E178) | Delivery | Operations | Operations query via Reporting | Task completion, on-time rate, workload | On demand | Rate formulas **TBD** |
| Dashboards (E180–E183) | Role summaries | Same calculators | Reporting | Reuse report/KPI queries | On demand; short cache optional | Must equal reports (AC-17) |

**Freshness.** Reports reflect committed data. A dashboard cache, if used, is short-lived, invalidated by `JournalEntryPosted`, and always returns `dataAsOf`. **Testing:** a test asserts that dashboard figures equal report figures and that the trial balance equals total debit and credit (TS-RPT-01, TS-ACC-04). Formulas not defined in the sources are recorded in the register (DR-19), not invented.

---

## 14. Cross-Cutting Concerns

| Concern | Location | Why | Test |
|---|---|---|---|
| Exception handling | API middleware → uniform error envelope | One predictable error shape | Each error category returns the right code |
| Structured logging | Host (Serilog or equivalent) | Support and monitoring | No secrets in logs (review) |
| Correlation ID | Middleware; propagated to events, jobs, audit | Trace a request across layers | Header echoed; present in audit |
| Audit | Pipeline behavior → Audit abstractions (same transaction) | SRS-AUD-004 | TS-AUD-01 |
| Validation | Application validators + Domain + DB | Defense in depth | Each rule at its layer |
| Transactions | `TransactionBehavior` | Atomic commands | TS-ACC-05 |
| Concurrency | `rowversion` token | No lost updates | TS-FIN-07 |
| Idempotency | `IdempotencyBehavior` + store | No duplicate financial effects | TS-FIN-05, 06 |
| Caching | Optional, dashboards only | Speed without wrong numbers | Staleness test |
| Health checks | Host | Readiness and liveness (E202–E204) | Smoke test |
| Configuration and secrets | Per-environment settings, secret store | No secrets in Git | Pipeline check |
| API documentation | OpenAPI (E205) | Frontend contract | Generated client builds |
| Privacy | Minimal data to AI; log redaction | Confidentiality | Review checklist |
| Performance monitoring | Metrics for latency, errors, job failures | SRS-NFR-011 | Dashboards once targets are set |

---

## 15. Testing Architecture and Quality Strategy

| Level | Scope | Tooling (Recommended) |
|---|---|---|
| Domain unit | Invariants, state machines, `Money`, invoice math, entry balance | xUnit |
| Application use case | Handlers with fakes for ports | xUnit + fakes |
| Validation | Validators per command | xUnit |
| Persistence integration | EF Core configurations, constraints, concurrency | Real SQL Server (container) |
| API integration | Auth, permissions, scope, error codes, idempotency, concurrency | `WebApplicationFactory` + test database |
| Architecture | Layer and module dependency rules | NetArchTest or ArchUnitNET |
| SignalR | Auth, delivery, reconnect recovery | Hub client in tests |
| Background | Job states, retry, duplicate protection | Test worker with controllable clock |
| AI | Fake provider: failure, bad numbers, scope | Test doubles |
| End-to-end | Critical lifecycle | API-level scripted flow; manual UI checklist at first |

**Priority is financial and security risk, not CRUD volume.** Key scenarios (IDs used in the traceability matrix):

| ID | Scenario |
|---|---|
| TS-FIN-01 | Invoice total = subtotal + tax − discount; client-supplied totals rejected |
| TS-FIN-02 | Issued invoice cannot be edited |
| TS-FIN-03 | Partial, full, and multiple payments produce correct balance and status |
| TS-FIN-04 | Payment over the remaining balance is rejected |
| TS-FIN-05 | Repeated payment request with the same key and payload replays the original result |
| TS-FIN-06 | Same key, different payload returns 409 |
| TS-FIN-07 | Two concurrent payments on one invoice: one succeeds or both fit; balance never wrong |
| TS-FIN-08 | Payment reversal restores the balance and posts a reversing entry |
| TS-ACC-01 | Unbalanced entry cannot be posted (422) |
| TS-ACC-02 | Posted entry cannot be edited or deleted (409) |
| TS-ACC-03 | Reversal creates a linked reversing entry (once DR-08 is approved) |
| TS-ACC-04 | Trial balance debit total equals credit total |
| TS-ACC-05 | If journal posting fails, the payment rolls back completely |
| TS-SEC-01…05 | 401, 403, data scope, refresh-token reuse, permission change takes effect |
| TS-CRM-01 | Only Qualified leads create opportunities; only Won converts |
| TS-CON-01 | Contract transitions and activation rules |
| TS-OPS-01…03 | Assignment needs an Active contract; task transitions; completion rule |
| TS-DOC-01 | Upload and download follow parent authorization |
| TS-RT-01 | Notification failure does not change committed business data |
| TS-RT-02 | Reconnect recovers missed notifications |
| TS-BG-01 | Retried job does not duplicate effects |
| TS-AI-01…03 | Provider failure handling; invented numbers rejected; scope enforced |
| TS-AUD-01 | Audit record written in the same transaction (failure rolls back the operation) |
| TS-RPT-01 | Dashboard figures equal report figures |
| TS-E2E-01 | Full lifecycle from lead to AI analysis with traceability at each step |

**Automate first:** TS-FIN, TS-ACC, TS-SEC, TS-CRM, TS-OPS. **Can start manual:** UI flows, SignalR visual checks, TS-E2E-01 on the screen, report layout.

---

## 16. Deployment and Runtime Architecture

| Topic | Recommendation (no cloud provider is documented) |
|---|---|
| Hosting | One ASP.NET Core process (API + hub + worker) behind HTTPS; Angular as static files from the same host or a static host |
| Database | SQL Server; separate databases per environment |
| Environments | Development (local), shared test, production-like demo |
| Configuration | Per-environment settings; secrets from user-secrets (dev) and environment variables or a secret store (prod) |
| Migrations | Generated in PRs; applied by a deployment step, not at app start in production |
| Logging/monitoring | Structured logs to a file or collector; health endpoints E202–E204 |
| AI provider | Endpoint and key in configuration; disabled flag for environments without a provider |
| SignalR | Single instance; a backplane is **TBD** if scaled out |
| Backups | Regular database backups and a tested restore; RPO/RTO **TBD** |

**Development setup:** local SQL Server (container optional), user-secrets, a **fake AI provider**, local file storage. **Production-ready additions:** HTTPS certificates, restricted CORS, rate limits, backups, monitoring, secret store.

---

## 17. Architecture Decision Records

| ID | Decision | Alternatives | Benefits | Trade-offs | Status |
|---|---|---|---|---|---|
| ADR-01 | **Modular monolith** | Microservices; plain layered monolith | One deployable, atomic payment+journal, simple for five developers | Boundaries need automated enforcement | Recommended (Module Arch ADR-001/008) |
| ADR-02 | **Clean Architecture, four projects, module folders** | Per-module projects | Simple builds, clear layers | Weaker compile-time module isolation | **Requires Approval** (CG-01) |
| ADR-03 | **Module communication via `Abstractions` and events** | Direct entity access | Isolation | Extra interfaces | Recommended |
| ADR-04 | **MediatR for use cases; no MediatR for domain logic or data shortcuts** | Application services | Uniform pipeline | Indirection | Confirmed direction (SRS-CQRS); scope rules Recommended |
| ADR-05 | **No generic repository; repositories only for aggregates that need them; queries project directly** | Generic repository everywhere | Less boilerplate | Discipline needed | Recommended |
| ADR-06 | **Unit of work in a transaction behavior** | Manual transactions | One place for atomicity | Handlers must not commit themselves | Recommended |
| ADR-07 | **Domain events: in-transaction for atomic reactions, after commit for side effects** | All after commit | Payment+journal atomic | Two dispatch phases | **Requires Approval** (CG-03) |
| ADR-08 | **Small outbox for application events** | In-memory after-commit only | No lost notifications | One extra table and worker | **Requires Approval** (CG-05) |
| ADR-09 | **SQL-backed job table with a hosted worker** | Hangfire; Quartz | No new infrastructure | Fewer features | Requires Approval (SRS-TBD-12) |
| ADR-10 | **SignalR for push; REST for retrieval** | Polling | Immediate awareness; reconnect-safe | Backplane if scaled | Confirmed (SRS-RT) |
| ADR-11 | **JWT + rotating refresh; permissions evaluated server-side** | Permissions only in token | Changes apply at once | A lookup per request (cacheable) | Recommended (SRS-AUTH-010 is a Recommendation) |
| ADR-12 | **Optimistic concurrency with `rowversion` exposed as `version`** | ETag/If-Match | Simple Angular handling | Transport decision open | **Requires Approval** (DR-09) |
| ADR-13 | **Short-TTL dashboard cache, invalidated by events** | No cache | Speed | Staleness rules | Recommended, optional |
| ADR-14 | **AI behind `IAiProvider`, read-only, via Reporting** | Direct data access | Safe, replaceable | More backend context code | Confirmed principles (SRS-AI); mechanics Recommended |
| ADR-15 | **Migrations owned by Infrastructure; one reviewer** | Per-developer migrations | Avoids conflicts | A review step | Recommended |
| ADR-16 | **Invoice aggregate owns Payments** | Payment as its own aggregate | One concurrency token for the balance | Larger aggregate | **Requires Approval** (CG-04) |

---

## 18. Requirements Traceability

Business and SRS requirement → module → use case → endpoint → entity → test. Mappings from the sources are exact; mappings marked *proposed* are this design's.

| Requirement(s) | Module | Use case | Endpoint | Entity | Test |
|---|---|---|---|---|---|
| BR-FR-003–006; SRS-FR-001–008 | Identity | Accounts, roles, permissions | E001–E020 | User, Role, Permission | TS-SEC-01…05 |
| BR-FR-001–002; SRS-FR-009–011 | Organization | Departments, employees | E021–E033 | Department, Employee | Employee deactivation test |
| BR-FR-007–008; SRS-FR-012–013 | CRM | Lead lifecycle | E034–E041 | Lead | TS-CRM-01 |
| BR-FR-009–011; SRS-FR-014–016 | CRM | Opportunity and conversion | E042–E050 | Opportunity, Client | TS-CRM-01 |
| BR-FR-012–013; SRS-FR-017–019 | CRM | Client and activities | E051–E060 | Client, CrmActivity | Client delete protection |
| BR-FR-014–017; SRS-FR-020–024 | Contracts | Contract lifecycle, catalog | E061–E082 | Contract, ContractService, Service | TS-CON-01 |
| BR-FR-018–025; SRS-FR-025–032 | Operations | Assignments, tasks | E083–E100 | Assignment, Task | TS-OPS-01…03 |
| BR-FR-026–027; SRS-FR-033–034 | Documents | Upload/download | E101–E108 | Document, DocumentLink | TS-DOC-01 |
| BR-FR-028–029; SRS-FR-035–036 | Operations | Timesheets | E109–E115 | Timesheet | Timesheet rules (applicability TBD) |
| BR-FR-030–037; SRS-FR-037–045 | Finance | Invoices, payments | E116–E134 | Invoice, Payment | TS-FIN-01…08 |
| BR-FR-038–041; SRS-FR-046–050 | Finance | Expenses | E135–E145 | Expense, ExpenseCategory | Expense validation tests |
| BR-FR-042–050; SRS-FR-051–059 | Accounting | Chart, entries, ledger, balances | E129, E146–E168 | Account, JournalEntry | TS-ACC-01…05 |
| BR-FR-051–061; SRS-FR-060–070 | Reporting / Operations | Reports, KPIs, dashboards | E099–E100, E169–E183 | Derived | TS-RPT-01 |
| BR-FR-062–067; SRS-FR-071–076 | AI | Analysis, anomalies, forecasts | E195–E201 | AIRequest, result | TS-AI-01…03 |
| BR-FR-068–070; SRS-FR-077–079 | Notifications | Inbox, push | E184–E188, hub | Notification | TS-RT-01, 02 |
| BR-FR-072–073; SRS-FR-081–082 | Audit | Audit review | E189–E190 | AuditLog | TS-AUD-01 |
| BR-FR-074; SRS-FR-083 | Platform | Jobs | E191–E194 | BackgroundJob | TS-BG-01 |
| AC-13 (full lifecycle) | All | End-to-end | many | many | TS-E2E-01 |
| SRS-FR-044 (overdue) | Finance | Scheduled job | none (internal) | Invoice | Overdue job test (proposed) |

---

## 19. Risks, Gaps, and Open Decisions

The complete register is in `FINORA-Consistency-and-Gap-Register.md`. The items that most affect this design:

| ID | Item | Why it matters | Proceed without it? |
|---|---|---|---|
| CG-01 / DR-01 | Solution structure | Everyone codes in it | No |
| DR-04 | Revenue recognition and account mapping | Accounting posting and reports | Partly (policy interface and seed chart) |
| DR-05 / DR-06 | Permission matrix and data scope | Authorization and tests | Partly (use API names and BRD roles) |
| CG-23 / DR-07 | Invoice header links | Finance schema | No |
| DR-09 | Concurrency transport | Every update DTO | No |
| DR-02 / DR-03 | Money format and currency | Every financial DTO | Partly |
| CG-03, CG-04 | Posting mechanism and invoice aggregate | Atomic payment design | No |
| DR-08 | Posted-entry reversal (BRP-01) | Journal behavior | Partly |
| CG-16…CG-22 | Route ownership mismatches | Module dependencies | Yes, with the recommended owners |
| DR-17 | AI provider | AI module | Yes (fake provider) |

---

## Appendix A — Diagram Index

| Required category | Where |
|---|---|
| System context | §4.1 |
| Container/component | §4.2 |
| Clean Architecture dependency direction | §4.3 |
| Module dependency map | §4.4 |
| Main business workflow | §3.4 (contract to task); full flow in Module Architecture §30 |
| Lead-to-client conversion | §3.3 |
| Contract-to-task | §3.4 |
| Invoice-to-payment-to-accounting | §3.5 |
| Notification and SignalR | §10 |
| AI analysis | §12 |
| Entity relationship diagrams | §7.1–§7.6 |
| Team dependency and roadmap | `FINORA-Implementation-Guide.md` (next stage) |

## Appendix B — Reading order for the team
1. This document, §1, §4, §5, §6.
2. Register Part D (the ten approvals).
3. API Specification for your modules.
4. The Implementation Guide for ownership and sprint 1.
