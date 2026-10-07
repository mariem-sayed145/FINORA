# DOCUMENT 2 — FINORA System Architecture Document

| Item | Value |
| --- | --- |
| Document | Document 2 — FINORA System Architecture Document |
| Version | 1.0 (Draft) |
| Date | 7 October 2026 |
| Source of truth | Document 1 — FINORA SRS v1.0 (derived from BRD v1.0) |
| Companion | API Specification (205 HTTP endpoints + 1 SignalR hub, `/api/v1`) |
| Output file | `FINORA-System-Architecture.md` |

**Labels used throughout**

| Label | Meaning |
| --- | --- |
| **Confirmed** | Directly required by the SRS. |
| `RECOMMENDATION` | Architectural decision made here because the SRS is silent. Not an approved business requirement. |
| `TBD — Requires Product/Architecture Decision` | Unresolved in the SRS. Carried over, not decided here. |

No application code, SQL scripts, or invented APIs appear in this document.

---

## 1. Architecture Overview

### 1.1 System purpose
FINORA is the backend of an AI-assisted financial ERP for a financial-services company (Accounting, Consulting, Tax, Audit). It implements one connected lifecycle:

**Lead → Opportunity → Client → Contract → Service → Assignment → Task → Document/Timesheet → Invoice → Payment → Journal Entry → Ledger → Reports → Dashboard → AI Analysis**

The system exposes business commands and queries over HTTP/JSON, real-time notifications over SignalR, background processing, an append-only audit trail, and AI-assisted analysis that is strictly advisory.

### 1.2 Architectural goals
| # | Goal | Source |
| -: | --- | --- |
| G1 | Financial correctness: books always balance, no partial postings | SRS-INT-001..008, BRU-01..03 |
| G2 | Accounting is the single source of financial truth | SRS-ACC-001 |
| G3 | Authorization everywhere (API, application, real-time, AI, documents, reports) | SRS-AUTHZ-007, SRS-NFR-014 |
| G4 | Full auditability and traceability | SRS-AUD-*, SRS-INT-005 |
| G5 | AI is advisory, scoped, numerically validated | SRS-AI-001..010 |
| G6 | Isolation of failures (notifications, AI, event handlers never corrupt business transactions) | SRS-INT-007, AC-18 |
| G7 | Maintainability: business rules independent of infrastructure | SRS-NFR-007 |
| G8 | Replaceable external dependencies (AI provider, file storage, backplane, job library) | SRS-DOC-002, SRS-TBD-06/12/13 |

### 1.3 Architectural principles
1. **Dependencies point inward.** Domain depends on nothing. Infrastructure implements Application-defined abstractions.
2. **One request = one use case.** Every business operation is a MediatR command or query (SRS-CQRS-001).
3. **Commands change state, queries never do** (SRS-CQRS-002).
4. **Server is authoritative.** Totals, balances, status, numbering, and permissions are computed server-side; client-supplied values are rejected.
5. **Atomic financial units of work.** Business change + ledger effect + audit are one transaction (SRS-INT-001, SRS-AUD-004).
6. **Events after commit.** Nothing is published or pushed before the transaction commits (SRS-CQRS-003).
7. **External systems behind ports.** AI, storage, notification push, and background execution are abstractions.
8. **Unresolved decisions stay unresolved.** TBD items remain configurable seams, not hard-coded assumptions.

### 1.4 Architecture style
- **Clean Architecture** (API, Application, Domain, Infrastructure).
- **CQRS-style logical separation** with MediatR, one shared SQL Server database (SRS-CQRS-004). No separate read store in this release.
- **Modular monolith** `RECOMMENDATION`: one deployable ASP.NET Core API with feature modules inside each layer. A microservice split is not justified by the SRS (single company, small team, graduation timeline: BRD C-07, C-08).
- **In-process event model** (MediatR notifications) with a persisted outbox `RECOMMENDATION`. No distributed message broker in the MVP.

### 1.5 System boundaries
- **Inside:** all FINORA business logic, data, notifications, audit, background jobs, AI orchestration.
- **Outside:** AI model internals, client UI/devices, bank and payment gateways (BRD Out of Scope), customer portal (OQ-01), email/SMS (not defined).

### 1.6 Major subsystems
Identity & Access, Organization, CRM, Contracts & Services, Operations (Assignments/Tasks), Documents, Timesheets, Billing (Invoices/Payments), Expenses, Accounting, Reporting, Dashboards, Notifications & Real-time, Audit, AI, Background Processing.

### 1.7 High-level architecture diagram
```mermaid
flowchart TB
    subgraph Clients["Clients (outside FINORA)"]
        WEB["Web / SPA client"]
    end

    subgraph FINORA["FINORA Backend (modular monolith)"]
        direction TB
        subgraph API["Presentation / API layer"]
            MW["Middleware: HTTPS, CORS, rate limit,<br/>correlation id, exception handling"]
            CTRL["Controllers (thin)"]
            HUB["SignalR Hub /hubs/notifications"]
        end
        subgraph APP["Application layer"]
            MED["MediatR"]
            PIPE["Pipeline behaviors:<br/>authz, validation, idempotency,<br/>transaction, audit, post-commit"]
            HAND["Command / Query handlers"]
            EVH["Event handlers"]
            AIO["AI orchestration"]
        end
        subgraph DOM["Domain layer"]
            ENT["Entities, value objects,<br/>domain services, domain events"]
        end
        subgraph INF["Infrastructure layer"]
            EF["EF Core + repositories + UoW"]
            IDN["ASP.NET Identity + JWT"]
            AIC["AI provider client"]
            STO["File storage adapter"]
            NOT["Notification push (SignalR adapter)"]
            BG["Background worker host"]
            AUDP["Audit persistence"]
            OBX["Outbox dispatcher"]
        end
    end

    SQL[("SQL Server")]
    FS[("File storage<br/>TBD provider")]
    AIP["External AI provider<br/>TBD"]

    WEB -->|HTTPS REST| MW --> CTRL --> MED
    WEB -->|WebSocket| HUB
    MED --> PIPE --> HAND --> ENT
    HAND --> EF
    EVH --> NOT --> HUB
    AIO --> AIC --> AIP
    EF --> SQL
    AUDP --> SQL
    OBX --> SQL
    STO --> FS
    BG --> SQL
    APP -. "depends on abstractions" .-> INF
```

---

## 2. Architecture Drivers

### 2.1 Functional drivers
| Driver (SRS) | Architectural impact |
| --- | --- |
| CRM pipeline with conversion rules (FR-012..019) | State machines in Domain; conversion as one transactional command; origin links preserved. |
| Contracts, lifecycle, services (FR-020..024) | Contract aggregate with contracted services; status transitions guarded in Domain; change audit with old/new values. |
| Assignments and tasks (FR-025..032) | Operations module; progress is derived (domain service); contract-status guard (SRS-OPS-011) crosses modules via an Application-level query. |
| Documents (FR-033/034) | Metadata in SQL, bytes behind `IFileStorage`; authorization derived from parent entity. |
| Timesheets (FR-035/036) | Optional module; applicability and approval are TBD, so it is isolated and feature-flaggable `RECOMMENDATION`. |
| Invoicing, payments (FR-037..045) | Billing aggregates enforce BRU-02/03; atomic payment unit of work; idempotency and concurrency mandatory. |
| Expenses (FR-046..050) | Expense module triggers accounting recognition via an event/command; anomaly check queued asynchronously. |
| Accounting (FR-051..059) | Double-entry aggregate (JournalEntry + lines); ledger/balance derived from posted lines only. |
| Reporting, dashboards (FR-060..070) | Query-side read services over posted data; no independent formulas. |
| AI (FR-071..076) | Dedicated AI orchestration pipeline, trusted-data builder, output validator; asynchronous execution. |
| Notifications (FR-077..079) | Persist-then-push; recipient resolution service; SignalR adapter behind an interface. |

### 2.2 Quality attribute drivers
| Attribute | Requirement | Architectural impact |
| --- | --- | --- |
| Security | SRS-NFR-001/002/014 | JWT + Identity, server-side permission evaluation, rate limiting, secure config, authorization in Application layer. |
| Authorization | SRS-AUTHZ-001..010 | Three-level model: role, permission, data scope. Resource-based checks inside handlers. |
| Financial accuracy | SRS-NFR-010, INT-008 | `decimal` money value object, defined precision/rounding (TBD), no floating point anywhere. |
| Consistency | SRS-INT-001/003/004 | ACID transactions, reconciliation query, trial-balance checks. |
| Auditability | SRS-AUD-004/005 | Audit written in the same transaction; append-only store. |
| Availability | SRS-NFR-006 (TBD) | Stateless API, health checks, restartable workers; targets TBD. |
| Scalability | SRS-NFR-004, RT-011 | Stateless API, horizontal scale-out path, SignalR backplane seam. |
| Observability | SRS-NFR-011/012 | Structured logs, correlation id propagation (request, event, job, audit), metrics, health endpoints. |
| Performance | SRS-NFR-003 (TBD) | Async heavy jobs, indexed read paths, pagination, optional caching. |
| Maintainability | SRS-NFR-007 | Clean Architecture, architecture tests, pipeline behaviors for cross-cutting concerns. |

---

## 3. System Context

```mermaid
flowchart LR
    subgraph Humans["Human actors (internal staff)"]
        ADM["Admin"]
        MGT["CEO / Management"]
        FIN["Finance"]
        HR["HR"]
        SAL["Sales"]
        MGR["Manager"]
        EMP["Employee"]
    end

    F["FINORA<br/>(internal system)"]

    subgraph Ext["External systems"]
        AIP["AI Provider<br/>TBD provider/model"]
        FS["File Storage<br/>TBD provider"]
        SQL[("SQL Server")]
    end

    ADM & MGT & FIN & HR & SAL & MGR & EMP -->|"HTTPS / JWT, SignalR"| F
    F -->|"minimum necessary,<br/>pre-calculated context"| AIP
    F <-->|"file bytes via abstraction"| FS
    F <-->|"EF Core"| SQL
```

| Element | Type | Explanation |
| --- | --- | --- |
| FINORA | Internal | Backend described in this document. |
| Admin, Management, Finance, HR, Sales, Manager, Employee | Human actors | Internal staff only. Clients do not log in (OQ-01). Roles per SRS §2. |
| AI Provider | External | Receives only a system-prepared, user-scoped, structured context. Provider/model, retention, and pseudonymization are TBD (SRS-TBD-06, OQ-07). Never a source of financial truth. |
| File Storage | External/infra | Database, file system, or cloud object storage: TBD (SRS-DOC-002). Hidden behind `IFileStorage`. |
| SQL Server | Infrastructure | System of record for business, identity, audit, outbox, and job data. |
| Notification mechanisms | Internal | SignalR push plus persisted notification history. No email/SMS channel in this release (SRS-RT-009). |
| Not present | — | Bank/payment gateway, tax-system integration, customer portal, email/SMS (BRD §29). |

---

## 4. Container / Component Architecture

```mermaid
flowchart TB
    subgraph API["FINORA API (single deployable)"]
        direction TB
        AUTH["Authentication & Identity"]
        AUTHZ["Authorization"]
        ORG["Organization Management"]
        CRM["CRM (Leads, Opportunities, Activities)"]
        CLI["Clients"]
        CON["Contracts"]
        SVC["Services"]
        ASG["Assignments"]
        TSK["Tasks"]
        DOC["Documents"]
        TMS["Timesheets"]
        INV["Invoicing"]
        PAY["Payments"]
        EXP["Expenses"]
        ACC["Accounting"]
        REP["Reporting"]
        DSH["Dashboards"]
        NTF["Notifications"]
        AUD["Audit"]
        AI["AI"]
        BGP["Background Processing"]
    end

    DB[("SQL Server")]
    FS[("File Storage")]
    AIP["AI Provider"]
    LOG["Logging / Monitoring sink"]
    CACHE[("Cache (optional)")]

    API --> DB
    DOC --> FS
    AI --> AIP
    API --> LOG
    DSH -.-> CACHE
    REP -.-> CACHE
```

### 4.1 Module interaction summary
| Module | Interacts with | How |
| --- | --- | --- |
| Authentication & Identity | All | Issues tokens; supplies `ICurrentUser` (id, roles, employee id). |
| Authorization | All | Permission and scope checks via pipeline behavior and `IAuthorizationService` abstractions. |
| CRM → Clients → Contracts → Services | Sequential lifecycle | Conversion and contract commands; events `OpportunityConverted`, `ContractStatusChanged`. |
| Contracts → Assignments → Tasks | Operations | Assignment creation queries contract status; task events update progress. |
| Tasks → Documents / Timesheets | Evidence | Parent-entity authorization reused. |
| Assignments → Invoicing | Billing readiness | `AssignmentCompleted` flags billable-ready (billing trigger TBD, OQ-12). |
| Invoicing ↔ Payments | Billing | One transaction for payment + balance + journal + audit. |
| Billing, Expenses → Accounting | Recognition | Creates journal entries with source references (policy TBD, OQ-11). |
| Accounting → Reporting → Dashboards → AI | Trusted chain | Each consumes the previous step's trusted output (SRS-ACC-010). |
| All → Audit | Cross-cutting | Written by pipeline behavior in the same transaction. |
| All events → Notifications | Reactions | Post-commit event handlers persist then push. |
| Reporting, AI → Background Processing | Heavy work | Job records plus worker execution. |

### 4.2 Shared infrastructure
| Component | Role | Status |
| --- | --- | --- |
| SQL Server | System of record | Confirmed |
| File storage | Document bytes | TBD provider; abstraction confirmed (SRS-DOC-002 recommendation) |
| Cache | Dashboard/report read acceleration | `RECOMMENDATION`, optional, staleness rules TBD (SRS §17) |
| Message/event mechanism | In-process MediatR notifications + SQL outbox | `RECOMMENDATION` |
| Logging | Structured logs (sink TBD) | `RECOMMENDATION` |
| Monitoring | Health checks, metrics | SRS-NFR-011 |
| AI provider | External model | TBD |

---

## 5. Clean Architecture Layer Design

```text
Presentation / API
        ↓
Application
        ↓
Domain
        ↑
Infrastructure   (implements Application/Domain abstractions)
```

```text
FINORA.sln
├── src
│   ├── FINORA.API
│   ├── FINORA.Application
│   ├── FINORA.Domain
│   └── FINORA.Infrastructure
└── tests
    ├── FINORA.UnitTests
    ├── FINORA.IntegrationTests
    └── FINORA.ArchitectureTests
```
(The prompt's `FINORA.Tests` is split into three test projects, see §41.)

### 5.1 FINORA.Domain
| Aspect | Description |
| --- | --- |
| Responsibility | Entities, aggregates, value objects, enums, domain services, domain events, business invariants (balanced entries, invoice math, state machines). |
| Allowed dependencies | None (BCL only). |
| Forbidden | EF Core, ASP.NET, MediatR (see note), Identity, HTTP, JSON serialization attributes, any I/O. |
| Folders | `Common`, `Identity`, `Organization`, `Crm`, `Contracts`, `Operations`, `Documents`, `Timesheets`, `Billing`, `Expenses`, `Accounting`, `Notifications`, `Audit`, `Ai`, `Events`, `ValueObjects`, `Exceptions` |
| Key abstractions | `AggregateRoot`, `IDomainEvent`, `Money`, `DomainException`, state-transition guards. |
| Note | Domain events are plain objects. Dispatch is the Application/Infrastructure concern, so Domain stays MediatR-free. |

### 5.2 FINORA.Application
| Aspect | Description |
| --- | --- |
| Responsibility | Use cases (commands/queries), handlers, validators, pipeline behaviors, DTOs, mapping, authorization policies/scope rules, event handlers, AI orchestration, ports for infrastructure. |
| Allowed dependencies | Domain; MediatR; FluentValidation; abstractions only. |
| Forbidden | EF Core, ASP.NET Core types, SignalR, concrete AI/storage clients, controllers. |
| Folders | `Common/Behaviors`, `Common/Abstractions`, `Common/Security`, `Common/Results`, `Features/<Module>/{Commands,Queries,Dtos,Validators,EventHandlers}`, `Ai`, `Reporting`, `Dashboards`, `Jobs` |
| Key interfaces | `ICurrentUser`, `IUnitOfWork`, `IRepository<T>` (selective), `IFinoraDbReadContext` (query side), `IIdempotencyStore`, `IAuditWriter`, `IPermissionEvaluator`, `IDataScopeResolver`, `IEventDispatcher`, `INotificationPublisher`, `IFileStorage`, `IAiProvider`, `IBackgroundJobScheduler`, `IClock`, `IAccountingPolicy` |

### 5.3 FINORA.Infrastructure
| Aspect | Description |
| --- | --- |
| Responsibility | EF Core `DbContext`, configurations, migrations, repositories, Identity, JWT issuing, idempotency store, audit persistence, outbox, file storage adapters, AI provider client, SignalR notification sender, background worker host, clock, health checks. |
| Allowed dependencies | Application, Domain, EF Core, Identity, SignalR abstractions, HTTP client libraries. |
| Forbidden | Business rules; referencing API. |
| Folders | `Persistence/{Configurations,Migrations,Repositories,Interceptors}`, `Identity`, `Security`, `Idempotency`, `Audit`, `Outbox`, `Storage`, `Ai`, `Realtime`, `BackgroundJobs`, `Time`, `Health` |

### 5.4 FINORA.API
| Aspect | Description |
| --- | --- |
| Responsibility | HTTP surface, controllers, request/response models, auth middleware, exception mapping, SignalR hub, OpenAPI, versioning, composition root (DI). |
| Allowed dependencies | Application, Infrastructure (composition root only). |
| Forbidden | Business logic; direct `DbContext` use; Domain entities in responses. |
| Folders | `Controllers/V1`, `Contracts` (request/response models), `Hubs`, `Middleware`, `Filters`, `Extensions`, `Configuration` |

### 5.5 Dependency rules (dependency inversion)
```mermaid
flowchart LR
    API --> APP["Application"]
    API --> INF["Infrastructure (composition root only)"]
    INF --> APP
    INF --> DOM["Domain"]
    APP --> DOM
```
Application declares `IFileStorage`, `IAiProvider`, etc. Infrastructure implements them. Business logic therefore never references SQL, HTTP clients, or SignalR, and can be tested with fakes. Architecture tests enforce these rules (§42).

---

## 6. Domain Architecture

Legend: **Fin?** = participates in a financial workflow.

| Entity | Responsibility | Key relationships / ownership | Lifecycle | Key invariants | Fin? |
| --- | --- | --- | --- | --- | --- |
| **User** | Login account (ASP.NET Identity) | 0..1 Employee; many Roles | Active, Inactive, Locked | One account per employee (TBC); last Admin cannot be deactivated | No |
| **Role** | Named access group | Many Users; many Permissions | Seeded (7 BRD roles) | Every user has ≥1 role; multi-role TBD | No |
| **Permission** | Named operation right (`Resource.Action`) | Many Roles | Catalog (TBD, SRS-TBD-03) | Names are Recommendations | No |
| **Department** | Organizational unit | Parent department; many Employees | Active, Inactive | Unique name; hierarchy depth TBD | No |
| **Employee** | Business person record | One Department; optional User; reporting line TBD | Active, Inactive | Unique work email/code; inactive gets no new work; no salary data | No |
| **Lead** | Prospect | Owner (Sales); 0..n Opportunities | New → Contacted → Qualified/Disqualified | Valid transitions; Disqualified needs reason | No |
| **Opportunity** | Potential engagement | One Lead; owner; converts to Client | Open → Proposal → Negotiation → Won/Lost | Created only from Qualified lead; Won requires value + service interest; converted once | Indirect |
| **Client** | Customer record | Origin Opportunity; many Contracts, Invoices | Active, Inactive | Duplicate prevention (attrs TBD); no deletion with history | Yes |
| **CRM Activity** | Interaction note | Lead/Opportunity/Client | Append-only | Text required | No |
| **Service** | Catalog item | Many ContractedServices | Active, Inactive | Unique code/name | No |
| **Contract** | Agreement (aggregate root) | One Client; many ContractedServices; owner | Draft → Active ↔ Suspended → Completed/Terminated | ≥1 service to activate; start ≤ end; terminate needs reason; changes audited | Yes |
| **Contract Service** | Service instance on contract | Contract, Service; 0..1 Assignment | Pending, InProgress, Completed, Cancelled | Price ≥ 0; edits only on Draft (Active TBD); billing basis TBD | Yes |
| **Assignment** | Delivery unit (aggregate root) | One ContractedService; one accountable Manager; many Tasks | Created, InProgress, OnHold, Completed, Cancelled | Only on Active contract (BRP-03); one manager; completion needs all tasks closed | Indirect |
| **Task** | Work item | One Assignment; one primary assignee | To Do, In Progress, Blocked, Completed, Cancelled | Valid transitions; assignee Active; rework by Manager only | No |
| **Document** | File metadata | ≥1 parent associations; uploader | Active, soft-deleted | Access follows parent; type/size validation (TBD) | Indirect |
| **Timesheet Entry** | Time record | Employee, Task | Draft, Submitted, Approved, Rejected (TBD) | Hours > 0; no future date; applicability TBD | Indirect |
| **Invoice** | Bill (aggregate root) | Client; optional Contract/Service/Assignment; many Lines, Payments | Draft → Issued → PartiallyPaid/Paid/Overdue; Cancelled | Total = Subtotal + Tax − Discount; Draft only editable; balance never client-set | Yes |
| **Invoice Line** | Billed item | One Invoice | Mirrors invoice | Quantity > 0; amount = qty × price | Yes |
| **Payment** | Money received | One Invoice; reversal link | Recorded, Reversed | Amount > 0; ≤ balance (BRP-06); never deleted | Yes |
| **Expense** | Company cost | Category; optional context; documents | Recorded, Approved, Rejected (approval TBD) | Amount > 0; date not future; category Active | Yes |
| **Account** | Chart-of-accounts node | Parent account; many Journal Lines | Active, Inactive | Unique code; type fixed once used | Yes |
| **Journal Entry** | Double-entry record (aggregate root) | Many Lines; source reference | Draft → Posted → Reversed | Σ debit = Σ credit; ≥2 lines; posted immutable (Proposed) | Yes |
| **Journal Entry Line** | One debit or credit | Entry, Account | Immutable once posted | Exactly one of debit/credit > 0; account Active | Yes |
| **Audit Record** | Immutable trace | Actor, entity, financial reference | Append-only | No update/delete; no secrets | Yes (references) |
| **Notification** | Persisted message | One recipient User | Unread → Read | Contains only recipient-visible data | No |

Not entities by design: Ledger and Account Balance are **derived** from posted lines (SRS-ACC-005/006). Background Job and Idempotency Record are infrastructure/Application records, not business entities.

---

## 7. Domain Relationships

```mermaid
erDiagram
    DEPARTMENT ||--o{ EMPLOYEE : has
    EMPLOYEE ||--o| USER : "may have account"
    USER }o--o{ ROLE : holds
    ROLE }o--o{ PERMISSION : grants
    LEAD ||--o{ OPPORTUNITY : "qualifies into"
    OPPORTUNITY ||--o| CLIENT : "converts to"
    CLIENT ||--o{ CONTRACT : signs
    CONTRACT ||--|{ CONTRACT_SERVICE : contains
    SERVICE ||--o{ CONTRACT_SERVICE : "instantiated as"
    CONTRACT_SERVICE ||--o| ASSIGNMENT : "delivered via"
    EMPLOYEE ||--o{ ASSIGNMENT : "manages"
    ASSIGNMENT ||--o{ TASK : breaks_into
    EMPLOYEE ||--o{ TASK : "assigned to"
    TASK ||--o{ DOCUMENT : "evidence"
    TASK ||--o{ TIMESHEET_ENTRY : "effort"
    CLIENT ||--o{ INVOICE : billed
    CONTRACT ||--o{ INVOICE : references
    INVOICE ||--|{ INVOICE_LINE : has
    INVOICE ||--o{ PAYMENT : receives
    EXPENSE }o--o| ASSIGNMENT : "optional context"
    EXPENSE ||--o{ DOCUMENT : "receipts"
    INVOICE ||--o{ JOURNAL_ENTRY : "source of"
    PAYMENT ||--o{ JOURNAL_ENTRY : "source of"
    EXPENSE ||--o{ JOURNAL_ENTRY : "source of"
    JOURNAL_ENTRY ||--|{ JOURNAL_ENTRY_LINE : has
    ACCOUNT ||--o{ JOURNAL_ENTRY_LINE : posted_to
    USER ||--o{ NOTIFICATION : receives
    USER ||--o{ AUDIT_RECORD : performs
```

### Lifecycle and boundaries
```mermaid
flowchart LR
    L[Lead] --> O[Opportunity] --> C[Client] --> K[Contract] --> S[Service] --> A[Assignment] --> T[Task] --> D["Document / Timesheet"] --> I[Invoice] --> P[Payment] --> J[Journal Entry] --> G[Ledger] --> R[Reports] --> DB[Dashboard] --> AI["AI Analysis"]
```

| Boundary | Explanation |
| --- | --- |
| Commercial (Lead…Contract) | Transitions guarded by state machines; origin links keep traceability (BRU-12). |
| Operational (Assignment…Timesheet) | Gated by contract status; completion raises billable-ready event. |
| Financial (Invoice…Ledger) | Atomic units of work; Accounting is the trusted source. |
| Analytical (Reports…AI) | Read-only; consume posted data; never write. |
| Aggregate boundaries | Contract (with services), Assignment, Invoice (with lines; payments reference by id), Journal Entry (with lines). Cross-aggregate references use ids, not object graphs. |

---

## 8. Application Layer Architecture

### 8.1 CQRS-style request flow
```mermaid
flowchart TB
    A["HTTP Request"] --> B["Controller"]
    B --> C["MediatR"]
    C --> D["Command / Query"]
    D --> E["Authorization"]
    E --> F["Validation"]
    F --> G["Handler"]
    G --> H["Domain"]
    H --> I["Repository / Unit of Work"]
    I --> J[("Database")]
```

### 8.2 Pipeline behaviors (commands)
```mermaid
flowchart TB
    A["Authentication Context (ICurrentUser, correlation id)"] --> B["Authorization (permission + data scope)"]
    B --> C["Validation (FluentValidation)"]
    C --> D["Idempotency check (financial commands)"]
    D --> E["Begin Transaction"]
    E --> F["Business Logic (handler + domain)"]
    F --> G["Audit (same transaction)"]
    G --> H["Commit (state + audit + outbox + idempotency record)"]
    H --> I["Post-Commit Events"]
```
Queries use only: authentication context, authorization (with scope filter), validation, handler. No transaction behavior, no audit (except sensitive reads, TBD in SRS-AUD-002).

`RECOMMENDATION` — behavior order (outermost first): Logging/Correlation → Authorization → Validation → Idempotency → Transaction (with audit and outbox inside) → Handler.

### 8.3 Responsibilities
| Element | Responsibility |
| --- | --- |
| Commands | Express intent (`RecordPayment`, `PostJournalEntry`). Carry input only. Marked with markers such as `IRequiresPermission`, `IIdempotentCommand`, `IAuditable`. |
| Queries | Read-only requests returning DTOs. Always scope-filtered. |
| Handlers | Orchestrate: load aggregates, call domain behavior, persist. No HTTP, no SQL strings. One handler per request. |
| Validators | Structural/format validation (FluentValidation). Business invariants stay in Domain. |
| DTOs | Boundary contracts. Entities never leave Application. |
| Mapping | Explicit projections/mappers. Queries project directly to DTOs. |
| Pipeline behaviors | Cross-cutting: authorization, validation, idempotency, transaction, audit, event dispatch, logging. |
| Domain services | Logic spanning aggregates without I/O (e.g., invoice total calculator, progress calculator). |
| Application services | Orchestration with I/O ports (e.g., `AiContextBuilder`, `RecipientResolver`). |
| Repository abstractions | Aggregate persistence for write side (see §27). |

### 8.4 Command result convention
Commands return a `Result` (success + identifiers, or failure + error category), mapped to HTTP status by the API layer (SRS-CQRS-005, SRS-ERR-001).

---

## 9. API / Presentation Architecture

| Concern | Design |
| --- | --- |
| Controllers | Thin: bind request → map to command/query → `Send` → map `Result` to HTTP. No business logic, no `DbContext`. Grouped by module under `Controllers/V1`. |
| Request/response models | Defined in `API/Contracts`. Mapped to Application commands. Backend-controlled fields are not present; unknown fields rejected with 400. |
| DTOs | Application DTOs inside the `data` envelope. `camelCase`, ISO-8601 UTC dates, exact-decimal money. |
| Validation | Boundary: model binding + FluentValidation; business: Domain/handlers. All failing fields returned together (SRS-ERR-002). |
| Authentication | JWT bearer middleware on every endpoint except `auth/login` and `auth/refresh`. |
| Authorization | `[Authorize]` as a coarse gate; real enforcement in Application pipeline (SRS-AUTHZ-007). |
| Exception handling | Global middleware maps exceptions to the uniform error envelope (§26). |
| Middleware order | Forwarded headers/HTTPS → exception handler → correlation id → security headers → CORS → rate limiter → authentication → authorization → endpoints. |
| Versioning | `/api/v1` URL segment (`RECOMMENDATION`, SRS-API-008 mechanism TBD). |
| Pagination | `page`, `pageSize` (default 20, max 100 `RECOMMENDATION`); `pagination.totalCount/totalPages`. |
| Filtering / sorting / searching | Whitelisted fields per endpoint; unknown `sortBy` → 400; `search` over named fields only. |
| Error handling | One envelope `{error:{code,message,details[],correlationId}}`. |
| Correlation IDs | `X-Correlation-Id` accepted or generated, echoed in header and body, pushed into log scope, events, jobs, audit. |
| OpenAPI | Generated and kept in sync (SRS-API-013). Exposure policy TBD. |

**Keeping controllers thin.** A controller method contains four steps only: map, send, translate result, return. Architecture tests assert that `FINORA.API` has no reference to `Microsoft.EntityFrameworkCore` or Domain entity types in action signatures.

---

## 10. Authentication Architecture

| Aspect | Design |
| --- | --- |
| Identity | ASP.NET Identity (user store, password hashing). No self-registration; Admin creates accounts (SRS-AUTH-001). |
| Access token | Short-lived JWT with identity and role claims (SRS-AUTH-002/010). Lifetime TBD (SRS-AUTH-003). |
| Refresh token | Opaque, hashed at rest, single-use, rotated; reuse revokes the token family (SRS-AUTH-004). Lifetime TBD. |
| Logout | Revokes the current refresh token (SRS-AUTH-005). |
| Token invalidation | Deactivation, role change, password change revoke all refresh tokens. Access token stays valid to expiry unless a revocation check is adopted: `TBD`. |
| Account deactivation | Inactive/Locked users cannot sign in; refresh denied; hub connections rejected. |
| Password handling | Hashed by Identity; never logged or audited. Policy, reset, forced change: `TBD` (SRS-AUTH-006). |
| Failed logins | Generic 401; counter; lockout threshold TBD (SRS-AUTH-008). |
| Security events | Login success/failure, lockout, logout, token reuse, password change are audited (SRS-AUTH-009). |

**Authentication vs authorization.** Authentication (middleware) establishes identity and yields `401` on failure. Authorization (Application pipeline) decides what that identity may do and see and yields `403`/`404`.

### 10.1 Login
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as AuthController
    participant M as MediatR (LoginCommand)
    participant I as Identity Service
    participant DB as SQL Server
    C->>A: POST /auth/login {identifier, password}
    A->>M: LoginCommand
    M->>I: Validate credentials, status, lockout
    I->>DB: Load user, roles, failed-attempt count
    alt invalid / inactive / locked
        I->>DB: Increment failures, write audit (failure)
        I-->>A: Failure
        A-->>C: 401 generic message
    else valid
        I->>DB: Reset failures, store hashed refresh token, write audit (success)
        I-->>A: Access JWT + refresh token
        A-->>C: 200 LoginResult
    end
```

### 10.2 Refresh token
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant A as AuthController
    participant M as MediatR (RefreshCommand)
    participant T as Token Service
    participant DB as SQL Server
    C->>A: POST /auth/refresh {refreshToken}
    A->>M: RefreshCommand
    M->>T: Validate token (hash lookup)
    T->>DB: Load token, family, user
    alt unknown / expired
        A-->>C: 401
    else already used or revoked
        T->>DB: Revoke entire family, audit token reuse
        A-->>C: 401
    else valid and user Active
        T->>DB: Mark used, insert rotated token (same family)
        T-->>A: New access + refresh token
        A-->>C: 200 LoginResult
    end
```

---

## 11. Authorization Architecture

### 11.1 Three layers
| Layer | Mechanism | Where evaluated |
| --- | --- | --- |
| **RBAC** | Roles (Admin, Management, Finance, HR, Sales, Manager, Employee) carried as JWT claims. Coarse gate. | API `[Authorize]` and Application pipeline. |
| **Fine-grained permissions** | Named `Resource.Action` permissions mapped to roles in the database. Evaluated server-side from the authoritative store so changes apply without waiting for token expiry (SRS-AUTH-010). Catalog: `TBD` (SRS-TBD-03). | `AuthorizationBehavior` via `IPermissionEvaluator`. |
| **Data scope / ownership** | Per-role scope rules: self (Employee), manager/team (Manager), ownership (Sales, TBD), company-wide (Finance/Management, TBC). Rules `TBD` (SRS-TBD-04). | `IDataScopeResolver` returns a scope specification applied to every query and checked in command handlers (resource-based). |

### 11.2 Enforcement points
| Point | Enforcement |
| --- | --- |
| API | Authentication, coarse role gate. |
| Application pipeline | Permission check before validation and business logic. |
| Handler | Resource-based check (e.g., "manager owns this assignment"), ownership. |
| Query | Scope predicate injected into every read (lists and single-item). |
| SignalR | Authenticated hub; server-derived groups; recipient-resolved payloads. |
| Documents | Parent-entity authorization plus `Documents.*` permission. |
| AI | Authorization before context generation; context built only from scoped queries. |
| Financial protection | Invoices, payments, expenses, accounting, reports restricted to Finance/Management (TBC, SRS-AUTHZ-005). |

Frontend checks are never relied upon.

### 11.3 Authorization flow
```mermaid
flowchart TB
    A["Request"] --> B{"Authenticated?"}
    B -- No --> E401["401 Unauthorized"]
    B -- Yes --> C{"Permission granted?"}
    C -- No --> E403["403 Forbidden"]
    C -- Yes --> D{"Resource in data scope?"}
    D -- No --> E404["403, or 404 to avoid leaking existence"]
    D -- Yes --> F{"Business rule satisfied?"}
    F -- No --> E422["422 / 409"]
    F -- Yes --> G["Execute"]
```

### 11.4 HTTP 401 vs 403 vs 404
| Code | Meaning in FINORA |
| --- | --- |
| 401 | Missing, invalid, or expired token; generic login failure. |
| 403 | Authenticated but lacks permission or requests an out-of-scope filter/operation. |
| 404 | Resource missing, or hidden by scope where existence must not leak (SRS-AUTHZ-008, Recommendation). |

### 11.5 Sensitive operations
Post journal entry, record payment, cancel invoice, change permissions, change contract status, request AI analysis require explicit permissions and are audited (SRS-AUTHZ-009). Permission changes raise `PermissionChanged`, revoke refresh tokens, and notify (N-15).

### 11.6 Role caching `RECOMMENDATION`
Permissions per user may be cached with short TTL and invalidated by `PermissionChanged`. Correctness takes priority: TTL expiry is bounded and an uncached check remains available.

---

## 12. Financial Data Integrity Architecture

### 12.1 Threats and controls
| Threat | Control |
| --- | --- |
| Invalid financial states | Domain state machines; constructor/method guards; DB check constraints. |
| Duplicate payments | `Idempotency-Key` plus unique index (§13). |
| Overpayment | Domain rule: amount ≤ remaining balance (BRP-06, Proposed; policy TBD, SRS-TBD-07). |
| Unbalanced journal entries | Domain invariant on post; line-level constraints; trial-balance monitoring. |
| Modification of posted entries | Domain guard returns 409; no update/delete path; reversal only (Proposed BRP-01). DB-level protection `RECOMMENDATION` (no UPDATE/DELETE permission on posted lines for the app role, or trigger). |
| Concurrent modifications | Optimistic concurrency token on invoices, payments, entries, accounts (§14). |
| Partial transactions | Single DB transaction per financial command; no best-effort background postings (SRS-BG-004). |
| Incorrect balances | Balance derived (`Total − Σ valid payments`); never stored as client input; reconciliation query (SRS-INT-003). |

### 12.2 Mechanisms
| Mechanism | Design |
| --- | --- |
| Database transactions | `IUnitOfWork` opened by `TransactionBehavior` for every command; `READ COMMITTED` with row versioning (`READ_COMMITTED_SNAPSHOT`) `RECOMMENDATION`; stricter locking only where needed. |
| Decimal precision | `Money` value object over `decimal`; EF column type `decimal(p,s)`; precision/scale `TBD` (SRS-INT-008). `RECOMMENDATION`: `decimal(19,4)` storage. Rounding policy `TBD` (SRS-INV-004), isolated in `IRoundingPolicy`. |
| UTC timestamps | `IClock` returns UTC; all stored `datetime2` UTC (SRS-NFR-015). |
| Atomic operations | Payment, invoice issue, journal post, payment/journal reversal each commit state, ledger effect, audit, outbox, idempotency record together. |
| Validation | Defense in depth: API structural → Application validators → Domain invariants → DB constraints. |
| Audit | Same transaction (SRS-AUD-004). If audit cannot be written the operation fails. |
| Single currency | Assumed; code is `TBD` (SRS-INV-013). |

### 12.3 Invoice → Payment → Journal Entry
```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant API as API
    participant P as Pipeline
    participant H as RecordPaymentHandler
    participant D as Domain (Invoice, Payment)
    participant ACP as IAccountingPolicy
    participant DB as SQL Server
    participant EV as Post-commit dispatcher
    C->>API: POST /invoices/{id}/payments + Idempotency-Key
    API->>P: RecordPaymentCommand
    P->>P: Authorize (Payments.Record), validate, idempotency lookup
    P->>DB: BEGIN TRANSACTION
    P->>H: Handle
    H->>DB: Load invoice (with concurrency token)
    H->>D: invoice.RecordPayment(amount, date, ...)
    D-->>H: Payment, new balance, new status (or rule violation)
    H->>ACP: Build journal entry (cash/bank vs receivable, mapping TBD)
    H->>D: Validate balanced, post entry
    H->>DB: Insert payment, update invoice, insert journal entry + lines
    P->>DB: Insert audit record, outbox events, idempotency outcome
    P->>DB: COMMIT
    P->>EV: Dispatch PaymentReceived, JournalEntryPosted
    EV-->>C: (async) notifications N-08, N-09, N-11
    P-->>C: 201 PaymentResult
```
On any failure before commit the transaction rolls back and no event is dispatched (SRS-ERR-003).

### 12.4 Journal Entry → Ledger → Reports
```mermaid
sequenceDiagram
    autonumber
    participant F as Finance user
    participant API as API
    participant H as PostJournalEntryHandler
    participant DB as SQL Server
    participant RQ as Report/Ledger Query Service
    F->>API: POST /journal-entries/{id}/post
    API->>H: PostJournalEntryCommand (Idempotency-Key, version)
    H->>DB: BEGIN; load entry + lines
    H->>H: Verify Draft, ≥2 lines, Σdebit = Σcredit, accounts Active
    H->>DB: Set Posted, postedAt; audit; outbox; COMMIT
    API-->>F: 200 Posted
    Note over DB: Ledger = posted lines only (derived)
    F->>API: GET /ledger/accounts/{id}, GET /reports/profit-and-loss
    API->>RQ: Query (authorized, scoped)
    RQ->>DB: Aggregate posted lines only
    RQ-->>F: Ledger / report (same calculation source as dashboards)
```

### 12.5 Reconciliation `RECOMMENDATION`
A `Reconcile` query compares Σ open invoice balances against the receivable ledger balance (SRS-INT-003), plus the trial-balance equality check (SRS-ACC-007). A mismatch is reported as an integrity incident, not silently corrected.

---

## 13. Idempotency Architecture

### 13.1 Design
| Aspect | Decision |
| --- | --- |
| Key transport | `Idempotency-Key` header, 8–128 chars, scoped per user + endpoint (matches API spec §9). |
| Storage | `IdempotencyRecord` table in SQL Server: key, user id, operation name, request hash, status (InProgress/Completed), response status, response body, created/expires. Unique index on (user, operation, key). |
| Duplicate detection | `IdempotencyBehavior` runs before the transaction opens work: looks up key. |
| Same key + same payload | Returns stored status/body with `Idempotent-Replayed: true`. No second effect. |
| Same key + different payload (hash mismatch) | `409` `IDEMPOTENCY_KEY_REUSED`. |
| Same key still in progress | `409` with `Retry-After`. |
| Missing key where required | `400`. |
| Transaction boundary | The idempotency row is inserted (InProgress) and completed **inside the same business transaction**, so it commits atomically with the effect. A crash before commit leaves no record and no effect, so the retry runs normally. A unique-index violation under race is caught and handled as "in progress". |
| Response replay | Stored serialized response returned verbatim. |
| Retention | `TBD — Requires Architectural/Product Decision`. `RECOMMENDATION`: ≥ 24 h to 7 days, purged by a scheduled job. |
| Failure handling | Business rule failures (4xx) are **not** stored as replayable outcomes `RECOMMENDATION`, so a corrected retry with the same key is possible only if payload changed → mismatch rule applies. Decision: store only successful outcomes; a failed attempt rolls back the InProgress marker. |

### 13.2 Which operations
| Operation | Endpoint | Idempotency |
| --- | --- | --- |
| Record Payment | `POST /invoices/{id}/payments` | **Required** (SRS-API-009, PAY-006) |
| Create Invoice | `POST /invoices` | **Required** |
| Post Journal Entry | `POST /journal-entries/{id}/post` | **Required** |
| Reverse Payment | `POST /payments/{id}/reverse` | **Required** |
| Reverse Journal Entry | `POST /journal-entries/{id}/reverse` | **Required** `RECOMMENDATION` |
| Issue / Cancel / Credit Invoice | `POST /invoices/{id}/issue|cancel|credit` | **Required** `RECOMMENDATION` |
| Record Expense | `POST /expenses` | Optional (supported) — may create a journal entry |
| Create Journal Entry (draft) | `POST /journal-entries` | Optional |
| AI job submissions | `POST /ai/*` | Optional (avoids duplicate jobs) |

Natural idempotency (state-guard) provides a second line: re-posting an already Posted entry returns 422; reversing an already Reversed payment returns 422.

---

## 14. Concurrency Architecture

```text
Client Version (token from last read)
      ↓
Server Current Version
      ↓
Match?
 ├── Yes → Update
 └── No  → 409 Conflict (CONCURRENCY_CONFLICT)
```

| Aspect | Design |
| --- | --- |
| Mechanism | `TBD` between ETag/If-Match and a `version` field (SRS-TBD-11). `RECOMMENDATION`: SQL Server `rowversion` column mapped as an EF Core concurrency token, exposed as an opaque `version` in DTOs. The transport can switch to ETag later without domain changes. |
| EF Core | `IsRowVersion()` / `IsConcurrencyToken()`; client's version is assigned to the original value before `SaveChanges`; `DbUpdateConcurrencyException` → 409. |
| Client retry | Re-read, re-apply, resubmit. Idempotency is unaffected by 409 on stale version. |

| Resource | Requirement |
| --- | --- |
| Invoice (update, lines, issue, cancel, credit) | **Required** |
| Payment (reverse) | **Required** |
| Contract (update, status actions) | **Required** |
| Task (update, assign, status) | **Required** |
| Journal entry (update, lines, post, reverse) | Required `RECOMMENDATION` |
| Account | Required `RECOMMENDATION` |
| Expense | Required `RECOMMENDATION` |
| Assignment | Required `RECOMMENDATION` |
| Leads, clients, employees, others | Optional (supported) |

**Payments on one invoice** are protected server-side regardless of client behavior (SRS-PAY-009): the invoice aggregate row carries the concurrency token and every payment command loads and updates it, so two concurrent payments serialize and the loser receives 409 and retries.

---

## 15. Transaction Architecture

```text
Command → Validate → Business Logic → DB Transaction → Audit → Commit → Publish Event → Notifications / Background Processing
```

| Phase | Inside transaction | After commit | Never before commit |
| --- | --- | --- | --- |
| State change (aggregates) | ✔ | | |
| Derived financial effects (balance, status, journal entry) | ✔ | | |
| Audit record | ✔ | | |
| Idempotency record | ✔ | | |
| Outbox event rows | ✔ (written) | dispatched | |
| Domain/integration event handlers | | ✔ | publishing |
| Notification persistence/push | | ✔ (own transaction) | ✔ |
| SignalR push, dashboard refresh | | ✔ | ✔ |
| Background job enqueue | outbox row inside, execution after | ✔ | execution |
| AI calls | | ✔ (job) | ✔ |

**Failure handling**
| Failure | Result |
| --- | --- |
| Validation/business error | Rollback; 4xx; no events. |
| Concurrency conflict | Rollback; 409. |
| Audit write failure | Rollback; operation fails (SRS-AUD-004, `RECOMMENDATION`, BRD TBC). |
| Event handler failure after commit | Isolated; logged; retried from outbox; never reverses the business commit (SRS-INT-007). |
| Crash after commit before dispatch | Outbox rows remain; dispatcher resumes. No lost events. |

---

## 16. Domain Events and Integration Events

### 16.1 Model
- **Domain events** are raised by aggregates (plain objects). They are collected by the `UnitOfWork`, persisted as **outbox** rows in the same transaction, and dispatched after commit as MediatR notifications `RECOMMENDATION`.
- **Integration events** (to outside systems) are not required; no message broker (SRS §20). If introduced later (e.g., for SignalR scale-out), it is marked as a future recommendation.

```mermaid
flowchart LR
    CMD["Command handler"] --> AGG["Aggregate raises domain event"]
    AGG --> UOW["UnitOfWork collects events"]
    UOW --> TX["Transaction: state + audit + outbox rows"]
    TX --> COMMIT["Commit"]
    COMMIT --> DISP["Outbox dispatcher"]
    DISP --> H1["Notification handler"]
    DISP --> H2["Accounting handler"]
    DISP --> H3["Operations handler"]
    DISP --> H4["Job enqueue handler"]
```

### 16.2 Event catalog
| Event | Raised by | Handlers / reactions | Notifications |
| --- | --- | --- | --- |
| LeadQualified | Lead.Qualify | Enable opportunity creation | Optional |
| OpportunityConverted | Convert command | Link client, audit | Sales/Mgmt (TBD) |
| ClientCreated | Client creation | Audit if financially relevant (TBD) | — |
| ContractCreated | Contract draft | Audit | Mgmt (TBD) |
| ContractStatusChanged | Contract transition | Block/allow assignments and billing | N-12 |
| AssignmentCreated | Assignment | Notify manager | N-01 |
| TaskAssigned | Task.Assign | Workload update | N-02 |
| TaskStatusChanged | Task status | Progress recalculation, status history | N-03 |
| TaskCompleted | Task completion | Progress, billing readiness | N-06 |
| AssignmentCompleted | Assignment.Complete | Flag billable-ready | N-13 + Finance (TBD) |
| InvoiceCreated | Invoice create | Audit | N-07 |
| InvoiceIssued | Invoice.Issue | Journal entry per policy (in-transaction when atomic, see note) | N-07, N-08 |
| PaymentReceived | Payment | Notifications | N-08, N-09 |
| InvoiceOverdue | Overdue job | Status → Overdue | N-10 |
| ExpenseRecorded | Expense | Journal entry per policy; queue anomaly job | Finance (TBD), N-18 |
| JournalEntryPosted | Post | Cache invalidation, notification | N-11 |
| PermissionChanged | Role/permission change | Revoke tokens, invalidate permission cache | N-15 |

**Important distinction.** Journal entries required for financial consistency (issue, payment, expense recognition) are created **inside** the originating transaction by the handler (SRS-PAY-004, SRS-INT-001), not by an after-commit event handler. After-commit events carry only side effects that may fail independently (notifications, cache invalidation, AI/anomaly queueing).

### 16.3 Handling rules
| Rule | Design |
| --- | --- |
| Publisher | `IEventDispatcher` reads outbox, publishes through MediatR. |
| Handlers | One class per reaction; independent; each own transaction if it writes. |
| Retries | Outbox row retried with backoff and max attempts (counts TBD, SRS-BG-003); failures are marked `Failed` and alerted. |
| Failure isolation | A failing handler never affects others or the originating command. |
| Idempotent handlers | Handlers record `(eventId, handlerName)` processed marker or use naturally idempotent writes (e.g., unique notification per event+recipient). |
| Ordering | Not guaranteed across aggregates; per-aggregate order preserved by outbox sequence `RECOMMENDATION`. |

---

## 17. Notification Architecture

```text
Business Event → Notification Handler → Persist Notification → SignalR → Connected Client
```

| Aspect | Design |
| --- | --- |
| Creation | Event handlers call `INotificationPublisher` with event data; `RecipientResolver` computes recipients using SRS-RT-005 mapping (unspecified recipients `TBD`). |
| Persistence | Notification rows for N-01..N-15, N-17, N-18 (SRS-RT-010). N-16 persistence TBD. Unique (event id, recipient, type) prevents duplicates on retry. |
| History | `GET /notifications` (recipient-only), paging, filter by read status and `createdFrom` (reconnect recovery). |
| Read/unread | `isRead`, `readAt`; mark read via REST (authorization and audit in one place). |
| Real-time delivery | After persistence, push through `IRealtimeNotifier` (SignalR adapter) to the user (and optional server-derived role group). |
| Payload | Type, priority, title, short message, related entity, action reference, id, timestamp (SRS-RT-004). Amounts only for roles allowed financial data. |
| Authorization | Recipient resolver applies scope; payload never contains data the recipient cannot read. |
| Failure | Push failure is logged; persisted notification remains retrievable (SRS-RT-007, AC-18). |
| Delivery guarantee | At-most-once push plus guaranteed retrieval (`RECOMMENDATION`, SRS-RT-008). |
| Preferences | `TBD` (SRS-FR-079, OQ-04). A seam exists in `RecipientResolver`. |

**Offline users.** Notification is persisted; no push. On next connect the client fetches unread/missed items by REST and de-duplicates by notification id. No email/SMS (SRS-RT-009).

---

## 18. SignalR Architecture

| Aspect | Design |
| --- | --- |
| Hub | One hub `/hubs/notifications` (`RECOMMENDATION` path; SRS-API-012 requires a single authenticated endpoint). |
| Authentication | Same JWT access token. Browser clients pass it as `access_token` query on negotiate/connect; the token is never logged. Inactive/Locked users rejected. |
| Authorization | `[Authorize]` on hub; no client-invoked methods that mutate state. |
| User targeting | Connection mapped to user id (`IUserIdProvider`). Delivery by user id. |
| Groups | Optional per-role groups assigned **server-side on connect** from current roles; clients cannot join groups. Group membership is refreshed on `PermissionChanged`. |
| Server → client | `ReceiveNotification`, `TaskStatusUpdated` (Should), `DashboardRefreshRequested` (Could). |
| Client → server | None required. |
| Lifecycle | Connect (validate token/status) → map user → join server-derived groups → serve → disconnect cleanup. |
| Token expiry | Server closes long-lived connection on expiry; client refreshes token and reconnects (SRS-RT-012). Exact behavior TBD. |
| Reconnect | Automatic reconnect; on reconnect fetch missed via `GET /notifications?createdFrom=...`. |
| Scale-out | Shared backplane required when more than one instance: `TBD` (SRS-TBD-13). Candidates: Redis backplane, Azure SignalR Service (`RECOMMENDATION` only when scaling out). |

### 18.1 Notification and dashboard refresh flow
```mermaid
sequenceDiagram
    autonumber
    participant BE as Business event (post-commit)
    participant NH as Notification handler
    participant DB as SQL Server
    participant HUB as SignalR Hub
    participant U as Connected client
    participant D as Dashboard view
    BE->>NH: PaymentReceived
    NH->>NH: Resolve recipients and scoped payload
    NH->>DB: Persist notification(s)
    NH->>HUB: Send ReceiveNotification to user / role group
    HUB-->>U: Push payload
    U->>DB: (REST) mark read when viewed
    BE->>HUB: DashboardRefreshRequested {dashboard}
    HUB-->>D: Signal (no data)
    D->>D: Re-fetch via authorized REST dashboard endpoint
```
Dashboard refresh carries **no figures**. The client re-queries through normal authorization, so scope and consistency with reports are preserved.

---

## 19. Background Processing Architecture

### 19.1 Workloads
AI analysis, anomaly detection, cash-flow forecasting, report summarization, large report generation, large calculations, notification processing, overdue detection, outbox dispatch, idempotency purge.

### 19.2 Design
| Aspect | Design |
| --- | --- |
| Job record | `BackgroundJob`: id, type, requester, parameters/scope summary, state, timestamps, result reference or error summary, correlation id, attempt count (SRS-BG-001). States: Queued → Running → Succeeded / Failed / Cancelled. |
| Job creation | A command (e.g., `RequestFinancialAnalysis`) authorizes, validates, writes the job row (and outbox/enqueue) in one transaction, returns `202` + job id. |
| Queue / worker | Hosted worker pulls Queued jobs (SQL-backed queue). Concurrency-limited per job type; AI and reports on separate worker pools (`RECOMMENDATION`). |
| Authorization context | Captured at submission (user id, role, scope) and re-evaluated at execution (SRS-BG-002). A user deactivated before execution → job fails. |
| Execution | Handler resolves the same Application services as synchronous paths (no business logic duplication). |
| Retries | Transient failures: limited attempts with exponential backoff (counts TBD); non-transient: fail immediately (SRS-BG-003). |
| Failure handling | State Failed, `errorSummary`, N-17 to requester. No partial or fabricated results (SRS-AI-006). |
| Status tracking | `GET /jobs`, `/jobs/{id}`, `/jobs/{id}/result`; N-17 on completion. |
| Cancellation | Requester cancels Queued jobs; running cancellation depends on library (TBD, SRS-BG-007). Cooperative `CancellationToken`. |
| Idempotency | Job execution guarded so retries cannot duplicate effects; financial postings are never background jobs (SRS-BG-004). Result writes are keyed by job id. |
| Scheduled jobs | Overdue detection (daily, schedule TBD), idempotency purge, outbox sweep. |
| Result retention | `TBD` (SRS-BG-005). |

### 19.3 Library choice
| Option | Notes |
|---|---|
| **RECOMMENDED OPTION:** `IHostedService`/`BackgroundService` workers with a SQL-backed `BackgroundJob` table | No new infrastructure; transactional enqueue; fits MVP, small team, single company. |
| Hangfire | Mature dashboard, retries, scheduling; adds dependency and its own storage tables. |
| Quartz.NET | Strong scheduling/cron; less natural for ad-hoc user jobs. |
| Azure Functions / queue services | Scalable; introduces cloud coupling not stated in SRS. |

All sit behind `IBackgroundJobScheduler`, so the choice stays open (SRS-TBD-12).

---

## 20. AI Architecture

### 20.1 Flow
```mermaid
flowchart TB
    Q["User Question"] --> AU["Authentication"]
    AU --> AZ["Authorization (AI permission + analysis type)"]
    AZ --> SC["User Data Scope"]
    SC --> TD["Trusted Financial Data (posted ledger, reports, KPIs)"]
    TD --> CALC["Backend Calculations"]
    CALC --> CTX["Structured AI Context (minimal, delimited)"]
    CTX --> AIM["AI Model (external, TBD)"]
    AIM --> VAL["Response Validation (numeric + structure)"]
    VAL --> FC["Facts + Commentary"]
    FC --> USR["User"]
```

| Stage | Component | Behavior |
| --- | --- | --- |
| Question | `Ai*Request` command | Free-text `question` is **untrusted data**. |
| Authentication | Standard pipeline | Same JWT. |
| Authorization | `AuthorizationBehavior` | Permission for AI use and for the capability (`Ai.*.Request`). Failure → 403, no data disclosure (SRS-AI-005). |
| User data scope | `IDataScopeResolver` | Scope captured at submission, re-applied in the job. |
| Trusted data | Existing report/ledger query services | Same queries used by reports/dashboards; posted data only. |
| Backend calculations | KPI/forecast services | All figures computed here (SRS-AI-001). Forecast numbers from a deterministic/statistical method where possible; AI only explains (`RECOMMENDATION`). |
| Structured context | `AiContextBuilder` | JSON with typed facts, period, source references; instructions separated from data; minimum necessary fields (SRS-AI-008). |
| AI model | `IAiProvider` port; adapter in Infrastructure | Provider/model TBD. Timeout, circuit breaker. |
| Response validation | `AiOutputValidator` | Parse structured output; every number must exist in the context or be marked estimate/forecast; reject or flag (policy TBD, SRS-AI-004). |
| Facts + commentary | `AiResult` | `calculatedFacts` (from context, with source) and `aiCommentary` (labelled). Facts block is **assembled by the backend**, never copied from model prose `RECOMMENDATION`. |
| Delivery | Job result + N-17 | Retrieved by requester only. |

### 20.2 The AI layer MUST NOT
| Prohibition | Enforcement |
| --- | --- |
| Modify financial data | AI module has no write repositories or command access; DB role for AI reads is read-only `RECOMMENDATION`; model has no tools. |
| Bypass authorization | Context built only via scoped queries; authorization before context generation. |
| Calculate trusted figures | Numbers originate only in backend calculators; validator rejects unknown numbers. |
| Access unauthorized records | Scope resolved from the requester; no unscoped retrieval path exists. |
| Expose sensitive data | Data minimization; pseudonymization policy TBD (OQ-07); output sanitization. |
| Trust user prompts | Prompt text is delimited as data; instructions fixed server-side. |

### 20.3 Capability classification
| Capability | SRS | Class | Architecture notes |
| --- | --- | --- | --- |
| Financial Analysis | FR-071 | **Must** | Context from reports/KPIs; async job. |
| Expense Anomaly Detection | FR-072 | **Should** | Approach `TBD` (rules / statistics / AI, OQ-08); `RECOMMENDATION`: rule/statistical detector in backend, AI only explains; false-positive review needs persisted flags (TBD, SRS-AI-010). |
| Cash Flow Forecasting | FR-073 | **Should** | Horizon `TBD` (OQ-09); deterministic forecast labelled `isEstimate`. |
| Report Summarization | FR-074 | **Should** | No new numbers; validator checks against report. |
| AI authorization / numeric integrity | FR-075/076 | **Must** | Cross-cutting guarantees above. |
| Persistence of AI results | SRS-AI-010 | **TBD** | Affects dashboard insights and anomaly review. |
| Conversational assistant | — | Future Scope | Not designed. |

### 20.4 Isolation from normal business commands
AI requests are separate commands that create **jobs**, run in a dedicated worker pool, use a read-only data access path, and cannot publish business events that change state. Failure or latency of the provider cannot affect any ERP transaction (SRS-INT-007).

---

## 21. AI Security Architecture

| Control | Design |
| --- | --- |
| Prompt-injection defense | Untrusted text (question, descriptions, notes) is placed in a data channel with explicit delimiters; system instructions are static server-side; the model has no tool or retrieval ability; output is parsed against a strict schema and sanitized (SRS-AI-007). |
| Authorization before context generation | Permission and scope are resolved before any data is read. Out-of-scope request → 403 without revealing existence/values. |
| Data minimization | Send aggregates and only needed fields; no raw PII, credentials, document contents, or free-text notes unless required; field allow-list per capability. |
| Sensitive information protection | Identifier pseudonymization policy `TBD` (OQ-07); provider data-retention terms must be verified (SRS-AI-008); retention/training opt-out is a precondition for go-live. |
| Output validation | Schema validation; length limits; remove markup/links; reject instructions to the user that imply actions. |
| Numeric validation | Extract numbers from commentary; each must match a context value (with tolerance only for declared rounding) or be marked estimate. Failing → flagged or rejected (policy TBD). |
| Hallucination protection | Facts block is backend-assembled; commentary cannot introduce authoritative figures; limitations stated for sparse data. |
| Trusted backend calculations | Single calculators shared with reports and dashboards (AC-17). |
| Provider isolation | `IAiProvider` adapter; secrets in secret store; egress limited to provider host; timeouts and circuit breaker; provider can be swapped or disabled by configuration. |
| Provider retention | `TBD` (SRS-TBD-06). |
| Logging | Log request metadata (user, type, scope summary, duration, token counts, validation outcome). **Never** log prompts containing financial payloads, secrets, or full responses. |
| Audit | Every request audited (SRS-AI-010). |

**Why the provider must never be the source of truth.** Language models can fabricate or mis-transcribe numbers, are non-deterministic, and are outside FINORA's audit and integrity controls. Financial truth must be reproducible and traceable to posted journal lines (BRU-04, BRU-08). The AI therefore explains and prioritizes, and every figure it shows is a backend fact with a source reference.

---

## 22. Document and File Storage Architecture

| Aspect | Design |
| --- | --- |
| Metadata | `Document` row: name, category, content type, size, uploader, upload time, soft-delete flag, storage key, checksum; `DocumentAssociation` rows to parent entities (task, assignment, contract, client, expense; list TBD). |
| Abstraction | `IFileStorage` (`SaveAsync`, `OpenReadAsync`, `DeleteAsync`) in Application; adapters in Infrastructure: database (varbinary), file system, cloud object storage. Provider `TBD` (SRS-TBD-05). |
| Provider isolation | Callers see only storage keys. Switching provider requires an adapter and a migration utility, not code changes in handlers. |
| Upload flow | Authorize against parent entity + `Documents.Upload` → validate (size, extension allow-list, content-type sniffing, executable rejection; limits TBD; malware scanning TBD) → generate storage key → store bytes → insert metadata + audit in a transaction → on DB failure delete orphan bytes (compensation) and a sweep job removes orphans. |
| Download/view flow | Authorize against parent + `Documents.Read` → stream via API (`nosniff`, `Content-Disposition`) → audit for sensitive categories. No direct public storage URLs. |
| Access control | Derived from parent entity; expense receipts restricted to Finance/Management (SRS-DOC-003). |
| Ownership | Uploader recorded; delete rights per permission (TBD, SRS-DOC-007). |
| Deletion | Soft delete; retention TBD. |
| Versioning | `TBD` (SRS-DOC-005). Storage key design allows versions later. |
| Audit | Upload, sensitive download, delete (SRS-DOC-006). |

```mermaid
sequenceDiagram
    participant U as User
    participant API as API
    participant H as UploadDocumentHandler
    participant AZ as Authorization
    participant FS as IFileStorage
    participant DB as SQL Server
    U->>API: POST /documents (multipart)
    API->>H: UploadDocumentCommand
    H->>AZ: Parent access + Documents.Upload
    H->>H: Validate file (size, type, content)
    H->>FS: Save bytes -> storageKey
    H->>DB: Insert metadata + associations + audit (transaction)
    H-->>U: 201 DocumentDto
```

---

## 23. Reporting Architecture

| Aspect | Design |
| --- | --- |
| Principle | Reports are read-only and computed from **posted** accounting data (AR from invoices/payments reconciled to the receivable account). No independent formulas (SRS §16, AC-06). |
| Source data | `JournalEntryLine` (Posted) joined to `Account`, with `sourceType/sourceId` for drill-down; invoice/payment tables for AR aging. |
| Calculation layer | `Reporting` query services in Application: `RevenueReport`, `ExpenseReport`, `ProfitAndLoss`, `AccountsReceivable`, `AccountsPayable` (TBD, OQ-15), `CashFlow` (method TBD), `TrialBalance`, `FinancialKpis`, `OperationalKpis`. KPI/report calculators are shared with dashboards and AI. |
| Read models | Same database; EF projections with `AsNoTracking`; optional SQL views/indexed views `RECOMMENDATION` for heavy aggregates. Materialized snapshots allowed only with reconciliation (SRS-ACC-006). |
| Performance | Date-range indexes on posted lines; pagination of breakdowns; async path for large reports via `POST /reports/generate` (threshold TBD, SRS-NFR-003). |
| Authorization | Per-report permissions (`Reports.*.Read`); Finance/Management company-wide; Manager limited to operational KPIs with scope. |
| Date filtering | `from/to` inclusive, entry-date based, UTC dates; as-of balances use `asOfDate`. |
| Consistency | Report metadata `{generatedAt, dataSource, parameters}`; same calculators → dashboard equals report (AC-17). Mismatched trial balance reported as integrity incident, not as an error. |
| Export | Formats `TBD`; no export subsystem designed. |

| Report | Source | Notes |
| --- | --- | --- |
| Revenue / Expenses / P&L | Ledger (revenue/expense accounts) | Account-type classification from chart of accounts. |
| Accounts Receivable | Invoices + payments reconciled to receivable ledger | Aging buckets TBD. |
| Accounts Payable | TBD | Supplier bill model undefined. |
| Cash Flow | Ledger (cash accounts) | Direct/indirect TBD. |
| Trial Balance | Ledger | Σ debit = Σ credit check. |
| Financial KPIs | Reports | Formulas (e.g., collection rate) TBD. |
| Operational KPIs | Tasks, assignments | Scope-limited for Managers. |

---

## 24. Dashboard Architecture

| Dashboard | Data | Scope |
| --- | --- | --- |
| CEO / Management | Revenue, expenses, profit, trend, receivables, overdue, cash, operational KPIs, latest AI insights (if persisted, TBD) | Company-wide |
| Finance | Invoices by status, overdue, recent payments, outstanding, expense summary, trial-balance status, anomalies | Company-wide financial |
| HR | **TBD** — the SRS defines no HR dashboard (§17). Not designed. | — |
| Sales | **TBD** — Sales/CRM KPIs are Could Have in BRD and not in SRS. Not designed. | — |
| Manager | Assignments/progress, team tasks by status, deadlines, workload | Own assignments/team |
| Employee | Own tasks, deadlines, recent notifications | Self |

| Concern | Design |
| --- | --- |
| Role-based | One query handler per dashboard; permission `Dashboards.<Role>.Read`. |
| KPI aggregation | Reuses report calculators; no dashboard-only formulas. |
| Query separation | Read-only handlers; no side effects. |
| Caching | `RECOMMENDATION`: optional short-TTL in-memory cache keyed by user scope and period, invalidated on `JournalEntryPosted`/payment events; must never show data contradicting reports (staleness rules TBD, SRS §17). `dataAsOf` always returned. |
| Live refresh | Signal-only via SignalR (Could, SRS-FR-084). |
| Authorization/scope | Same resolver as other queries; unavailable values returned as `null` with marker, never fabricated (WF-10). |

---

## 25. Audit Architecture

| Aspect | Design |
| --- | --- |
| Captured fields | actor, action, entity type/id, timestamp (UTC), outcome, old values, new values, correlation id, financial reference (type + id) (SRS-AUD-001). |
| Write path | `IAuditWriter` invoked by `AuditBehavior` for commands marked `IAuditable`, inside the business transaction; for entity changes, an EF `SaveChanges` interceptor can capture old/new values for configured entities `RECOMMENDATION`. Framework choice `TBD` (SRS-AUD-008). |
| Append-only | Table with no update/delete code path; database role for the app denies `UPDATE/DELETE` on the audit table `RECOMMENDATION`. Optional hash chaining for tamper evidence (future). |
| Failure policy | Audit failure fails the operation (SRS-AUD-004, `RECOMMENDATION`; BRD TBC). Security-event audit (e.g., failed login) uses its own transaction. |
| Auditable operations | Per SRS-AUD-002: security events, permission/role changes, (de)activation, contract changes, invoice and payment operations, expense changes, journal entry create/post/reverse, financial corrections, AI requests, audit review (scope TBD). |
| Review | `GET /audit-logs` with filters (user, entity, action, date, financial reference, correlation id). Reviewer roles `TBD` (OQ-17, SRS-AUD-006); permission `Audit.Read`. |
| Retention | `TBD` (SRS-AUD-009). Design allows partitioning by date and archival. |
| Never stored | Passwords, tokens (access/refresh), secrets, connection strings, full document contents (SRS-AUD-007). Old/new values pass through a redaction allow-list. |
| Growth | Date partitioning and covering indexes on (entity, time), (user, time), (financial reference). |

---

## 26. Error Handling Architecture

| Category | HTTP | SRS code | Source |
| --- | --- | --- | --- |
| Invalid input | 400 | SRS-ERR-400 | Validators, model binding |
| Unauthenticated | 401 | SRS-ERR-401 | Auth middleware, login failure |
| Forbidden | 403 | SRS-ERR-403 | Authorization behavior |
| Not found | 404 | SRS-ERR-404 | Handlers/scope |
| Conflict | 409 | SRS-ERR-409 | Duplicates, concurrency, idempotency, protected records |
| Business rule | 422 | SRS-ERR-422 | Domain exceptions/results |
| Bad upstream response | 502 | SRS-ERR-502 | AI provider invalid response |
| Service unavailable | 503 | SRS-ERR-503 | AI provider down (`AI_PROVIDER_UNAVAILABLE`) |
| Internal | 500 | SRS-ERR-500 | Unexpected |

**Standard error response**
```json
{
  "error": {
    "code": "SRS-ERR-422",
    "message": "Payment exceeds the remaining invoice balance.",
    "details": [ { "field": "amount", "code": "PAYMENT_EXCEEDS_BALANCE", "message": "..." } ],
    "correlationId": "guid"
  }
}
```
Category is conveyed by `code` and HTTP status; `details[].code` is a stable machine reason.

| Mechanism | Design |
| --- | --- |
| Global exception middleware | Catches unhandled exceptions → 500 envelope; logs with correlation id; never returns stack traces or sensitive data. |
| Result-based failures | Handlers return typed failures (validation, not found, forbidden, conflict, rule violation) mapped centrally. |
| Validation errors | All failing fields listed (SRS-ERR-002). |
| Business rule errors | `DomainException` → 422 with rule code. |
| Concurrency errors | `DbUpdateConcurrencyException` → 409 `CONCURRENCY_CONFLICT`. |
| External service errors | Adapter exceptions mapped to 502/503; job failures recorded, not thrown to the original user. |
| Rate limit | 429 + `Retry-After` is outside the SRS error model; thresholds TBD (`RECOMMENDATION`). |
| Logging | 4xx at information/warning, 5xx at error, always with correlation id; no secrets/payload dumps. |
| No partial state | Transaction rollback guarantees (SRS-ERR-003). |