# FINORA — Master Backend Execution & 6-Sprint Project Plan

| Document Metadata | Value |
| :--- | :--- |
| **Project Name** | FINORA — AI-Powered Financial ERP System (Graduation Project) |
| **Document Version** | 2.0 (Authoritative Implementation Baseline) |
| **Supercedes** | Plan.md v1.0 (8-week / 24-day draft) |
| **Date** | October 20, 2026 |
| **Scope** | Backend API, Domain Model, Database Persistence, Quality Assurance, and Documentation |
| **Target Execution** | 6 Weeks × 3 Working Days/Week = **18 Working Days** (90 Person-Days Total) |
| **Team Size** | 5 Engineers (Person A, Person B, Person C, Person D, Person E) |
| **Primary Sources of Truth** | BRD v1.0, SRS v1.0, System Architecture v1.0, Module Architecture v1.0, Database Requirements Spec v1.0, API Spec v1.0 |

---

## 1. Project Overview & Objectives

**FINORA** is an enterprise-grade Financial ERP platform developed for financial services companies (Accounting, Financial Consulting, Tax, and Audit services). It unifies commercial, operational, and financial processes into a strictly tracked, deterministic chain of business activity:

$$\text{Lead} \rightarrow \text{Opportunity} \rightarrow \text{Client} \rightarrow \text{Contract} \rightarrow \text{Service} \rightarrow \text{Assignment} \rightarrow \text{Task} \rightarrow \text{Timesheet} \rightarrow \text{Invoice} \rightarrow \text{Payment} \rightarrow \text{Journal Entry} \rightarrow \text{Ledger} \rightarrow \text{Reports} \rightarrow \text{AI Advisory}$$

### Core Non-Negotiable Engineering Principles
1. **Accounting Single Source of Financial Truth (BRU-04, SRS-ACC-001):** Authoritative financial metrics (revenue, receivables, profit) are calculated exclusively from posted double-entry journal entries in the General Ledger. Invoices and payments are source operational documents that feed the ledger.
2. **Deterministic Double-Entry Integrity (BRU-01, SRS-JE-002):** The sum of debits must strictly equal the sum of credits ($\sum \text{Debits} = \sum \text{Credits}$) for every posted journal entry. No unbalanced entries or partial postings are permitted.
3. **AI is Read-Only and Advisory (BRU-08, SRS-AI-009):** AI services operate under user-scoped read permissions, receive structured financial summaries, and cannot autonomously post, modify, or approve financial transactions or invoices.
4. **Clean Architecture & Domain Independence:** Domain entities and business rules remain strictly isolated from external libraries, infrastructure frameworks, and presentation logic.
5. **Continuous Quality Assurance:** Testing (unit, integration, financial edge cases) occurs in every sprint alongside development, not as an afterthought.

---

## 2. Baseline Architecture & Repository Mapping

All development aligns strictly with the established Visual Studio solution structure in [Finora.sln](file:///c:/Users/Mariam/OneDrive/Desktop/FINORA/Finora.sln). No project renaming or ad-hoc layer alterations are permitted.

```text
Finora.sln
├── src/
│   ├── ERP.Domain/              # Aggregate roots, entities, value objects, domain events, business invariants
│   │   ├── Common/              # Entity<T>, AggregateRoot, ValueObject, IDomainEvent
│   │   ├── Entities/            # User, Role, Department, Employee, Lead, Opportunity, Client, Contract,
│   │   │                        # Service, Assignment, Task, Timesheet, Invoice, Payment, Expense, Account, JournalEntry
│   │   ├── Enums/               # Status codes, AccountCategory, PaymentMethod, TaskPriority
│   │   ├── Events/              # InvoiceIssuedEvent, PaymentReceivedEvent, JournalEntryPostedEvent
│   │   └── ValueObjects/        # Money, Email, Address, Percentage
│   │
│   ├── ERP.Application/         # CQRS use-cases, MediatR handlers, FluentValidation, domain event handlers
│   │   ├── Abstractions/        # IFinoraDbContext, IJwtTokenGenerator, ICurrentUser, IFileStorage
│   │   ├── Behaviors/           # ValidationBehavior, LoggingBehavior, TransactionBehavior
│   │   ├── Common/              # Result<T>, PaginatedList<T>, Mappings
│   │   ├── Exceptions/          # ValidationException, NotFoundException, FinancialRuleException
│   │   └── Features/            # Module feature vertical slices (Commands, Queries, Validators, DTOs)
│   │       ├── Identity/
│   │       ├── Organization/
│   │       ├── CRM/
│   │       ├── ContractsServices/
│   │       ├── Operations/
│   │       ├── Billing/
│   │       ├── Payments/
│   │       ├── Accounting/
│   │       ├── Reporting/
│   │       └── Notifications/
│   │
│   ├── ERP.Infrastructure/       # EF Core 8, SQL Server persistence, migrations, Identity, audit logging
│   │   ├── Persistence/
│   │   │   ├── Context/         # FinoraDbContext (DbSets, model building)
│   │   │   ├── Configurations/  # Fluent API EntityTypeConfigurations with precision & foreign keys
│   │   │   ├── Migrations/      # EF Core versioned schema migrations
│   │   │   ├── Interceptors/    # AuditableEntityInterceptor (CreatedAt, CreatedBy, UpdatedAt)
│   │   │   └── Repositories/    # Custom repositories if specialized querying is required
│   │   ├── Identity/            # ApplicationUser, TokenService, PasswordHasher
│   │   └── Services/            # DateTimeProvider, FileStorageService, SystemClock
│   │
│   └── ERP.API/                 # ASP.NET Core Web API 8.0, controllers, JWT auth middleware, Swagger UI
│       ├── Controllers/         # RESTful API controllers grouped by business domain
│       ├── Middleware/          # GlobalExceptionHandlerMiddleware, RequestLogMiddleware
│       ├── Configurations/      # SwaggerConfiguration, AuthenticationSetup, CorsPolicySetup
│       └── Program.cs           # Composition root, service registrations, HTTP request pipeline
│
└── tests/
    ├── ERP.UnitTests/           # Domain entity unit tests, financial calculators, FluentValidation rules
    └── ERP.IntegrationTests/    # WebApplicationFactory, in-memory/test DB, API controller tests
```

---

## 3. Team Structure & Responsibility Allocation

| Role | Provisional Code | Member Focus & Core Responsibilities | Capacity (18 Days @ 6.5h) |
| :--- | :---: | :--- | :---: |
| **Backend Lead & Architecture** | **Person A** | Clean architecture enforcement, DI container, pipeline behaviors (Validation, Logging, Transactions), JWT auth & authorization policies, API composition root, code reviews, final release integration. | 117 Hours |
| **Database & Domain Architect** | **Person B** | Domain aggregate roots, base entity primitives, EF Core 8 DbContext, Fluent API entity configurations, decimal precision rules, migrations, audit interceptors, data integrity constraints. | 117 Hours |
| **CRM & Operations Specialist** | **Person C** | Identity administration, Organization (Departments, Employees), CRM (Leads, Opportunities, Clients), Contracts & Services catalog, Operations (Assignments, Tasks, Timesheets), CQRS handlers & endpoints. | 117 Hours |
| **Finance & Accounting Specialist** | **Person D** | Invoicing lifecycle & math, Payments & allocations, Expenses, Chart of Accounts, Journal Entry posting with double-entry balance validation ($\sum D = \sum C$), Ledger updates, Financial Reports. | 117 Hours |
| **QA, Integration & Docs Engineer** | **Person E** | Automated test fixtures (`WebApplicationFactory`), financial calculation test suites, API security & authorization testing, regression test management, Postman collection, OpenAPI spec validation, documentation updates. | 117 Hours |
| **Total Team Capacity** | **5 Members** | **Full 18 Working Days (3 days/week × 6 weeks)** | **585 Engineering Hours** |

---

## 4. Scope Prioritization & Delivery Boundaries

### Capacity Analysis & The 205-Endpoint Reality
The API Specification documents **205 HTTP endpoints and 1 SignalR hub**.  
With 5 developers working 18 days (585 total engineering hours), implementing all 205 endpoints with complete CQRS slices, FluentValidation, domain invariant logic, integration tests, and documentation would allow only **2.85 hours per endpoint**. This is mathematically unsustainable and would jeopardize system quality, financial correctness, and security.

Therefore, the scope is rigorously prioritized into a **Defensible Core Financial MVP** and a **Deferred Scope**:

```text
[ Documented Scope: 205 Endpoints ]
  ├── P0: Foundation & Core Primitives (Sprint 1)
  ├── P1: Core Business Lifecycle MVP (Sprints 2–5) [~75 High-Value Core Endpoints]
  │       ├── Identity & Auth (Login, Token Refresh, Role Enforcement)
  │       ├── Organization (Departments, Employees)
  │       ├── CRM (Leads, Opportunities, Clients)
  │       ├── Contracts & Services (Catalog, Contract Terms)
  │       ├── Operations (Assignments, Tasks, Basic Timesheet submission)
  │       ├── Billing & Payments (Invoices, Invoice Lines, Payments, Allocations)
  │       ├── Accounting Core (Chart of Accounts, Journal Entries, Ledger, Balancing)
  │       └── Financial Reports (Trial Balance, Income Statement, AR Aging)
  └── P2/P3: Secondary & Deferred Scope (Backlog / Post-MVP)
          ├── Real-time SignalR Hub (/hubs/notifications) [P2]
          ├── Document Binary Storage (delegated to metadata-only) [P2]
          ├── Advisory AI Financial Integration [P3 - Simulated / Mock Client]
          ├── Internal Chat & Messaging [EXCLUDED - Won't Have in Release 1]
          ├── Meetings Module [EXCLUDED - Won't Have in Release 1]
          └── Distributed Redis Caching & Hangfire Queue [P3 - In-memory / Background fallback]
```

---

## 5. Decision Register

| Decision ID | Topic / Technical Question | Impacted Modules | Recommended Default / Resolution | Authority Required | Deadline | Consequence of Inaction |
| :---: | :--- | :--- | :--- | :---: | :---: | :--- |
| **DEC-01** | **Monetary Decimal Precision** | Billing, Payments, Expenses, Accounting | Enforce SQL Server `decimal(18, 4)` for unit prices, exchange rates, and internal math; `decimal(18, 2)` for final invoice totals, display balances, and journal entries. | Team Lead / DB Lead | Sprint 1, Day 1 | Inconsistent rounding errors across invoice line items and ledger balances. |
| **DEC-02** | **SQL Server Deployment Baseline** | Persistence, Infrastructure, Testing | Local developer SQL Server Express / LocalDB instance with unified connection string standard; Docker SQL Server image optional for CI. | Team Lead | Sprint 1, Day 1 | Developers unable to apply migrations or run integration test fixtures against a real engine. |
| **DEC-03** | **Identity & Role Enforcement Strategy** | Identity, API, Operations, Finance | Use ASP.NET Core Identity with role-based claims (`Admin`, `Finance`, `Sales`, `Manager`, `Employee`) mapping directly to endpoint permissions. | Team Lead | Sprint 1, Day 2 | Broken authorization middleware and inability to test endpoint security. |
| **DEC-04** | **Double-Entry Balance Enforcement** | Accounting, Domain | Model `JournalEntry` as a strict Domain Aggregate Root. The `.Post()` method strictly verifies $\sum \text{Debits} == \sum \text{Credits}$ and $\text{Lines} \ge 2$. Throw `UnbalancedJournalEntryException` otherwise. | Finance Lead | Sprint 1, Day 2 | Corrupted general ledger state where financial books do not balance. |
| **DEC-05** | **Out-of-Scope Folder Cleanup** | ERP.Application, ERP.Domain | Remove placeholder folders for `Meetings` and `Messages` in `ERP.Application/Features`. Reorganize into confirmed Module Architecture domains. | Team Lead | Sprint 1, Day 1 | Developer confusion and wasted hours implementing de-scoped features. |
| **DEC-06** | **AI Integration Scope & Provider** | AI Module, Reporting | Keep AI strictly advisory and read-only. Implement an `IAiAnalysisService` with a deterministic local simulation adapter first; integrate live provider API key only in Sprint 6 if keys and budget permit. | Team Lead | Sprint 4, Day 3 | Implementation blocked waiting for paid external API keys. |

---

## 6. End-to-End Dependency & Critical Path Graph

```mermaid
graph TD
    classDef p0 fill:#ffebee,stroke:#c62828,stroke-width:2px;
    classDef p1 fill:#e8f5e9,stroke:#2e7d32,stroke-width:2px;
    classDef p2 fill:#e3f2fd,stroke:#1565c0,stroke-width:2px;

    %% Sprint 1: Foundation
    subgraph S1["Sprint 1: Foundation & Security Baseline"]
        T1["S1-P0: Core NuGets & Packages"]:::p0 --> T2["S1-P0: Base Domain Primitives"]:::p0
        T1 --> T3["S1-P0: EF Core DbContext & SQL Setup"]:::p0
        T1 --> T4["S1-P0: MediatR & Validation Pipeline"]:::p0
        T3 --> T5["S1-P0: Initial Migration & DB Schema"]:::p0
        T4 --> T6["S1-P0: JWT Auth & Identity Setup"]:::p0
        T2 --> T7["S1-P0: Test Fixtures & WebAppFactory"]:::p0
    end

    %% Sprint 2: Identity, Org, CRM
    subgraph S2["Sprint 2: Identity, Organization & CRM"]
        T5 & T6 --> T8["S2-P1: Users, Roles & Auth Endpoints"]:::p1
        T8 --> T9["S2-P1: Departments & Employees"]:::p1
        T9 --> T10["S2-P1: CRM - Leads & Opportunities"]:::p1
        T10 --> T11["S2-P1: Client Onboarding Workflow"]:::p1
        T11 --> T12["S2-P1: CRM & Auth Integration Tests"]:::p1
    end

    %% Sprint 3: Contracts & Operations
    subgraph S3["Sprint 3: Contracts, Services & Operations"]
        T11 --> T13["S3-P1: Services Catalog"]:::p1
        T13 --> T14["S3-P1: Contracts & Contract Lifecycle"]:::p1
        T14 --> T15["S3-P1: Assignments & Task Management"]:::p1
        T15 --> T16["S3-P1: Timesheets & Work Submission"]:::p1
        T16 --> T17["S3-P1: Operations Workflow Test Suite"]:::p1
    end

    %% Sprint 4: Billing & Payments
    subgraph S4["Sprint 4: Billing, Payments & Expenses"]
        T14 & T16 --> T18["S4-P1: Invoicing Engine & Line Calculation"]:::p1
        T18 --> T19["S4-P1: Invoice Lifecycle (Draft/Approved/Issued)"]:::p1
        T19 --> T20["S4-P1: Payment Ingestion & Allocation"]:::p1
        T18 --> T21["S4-P1: Expenses Tracking & Linking"]:::p1
        T20 --> T22["S4-P1: Financial Calculation & Rounding Tests"]:::p1
    end

    %% Sprint 5: Accounting Core & Reports
    subgraph S5["Sprint 5: Accounting Core & Financial Reports"]
        T20 & T21 --> T23["S5-P1: Chart of Accounts & General Ledger"]:::p1
        T23 --> T24["S5-P1: Journal Entry Engine & Balancing Invariant"]:::p1
        T24 --> T25["S5-P1: Auto-Posting from Invoices & Payments"]:::p1
        T25 --> T26["S5-P1: Trial Balance & Income Statement"]:::p1
        T26 --> T27["S5-P1: Ledger Reconciliation & Audit Tests"]:::p1
    end

    %% Sprint 6: Delivery & Hardening
    subgraph S6["Sprint 6: Quality, Integration & Handover"]
        T27 --> T28["S6-P1: End-to-End System Integration Test"]:::p1
        T28 --> T29["S6-P2: Audit Interceptors & Security Review"]:::p2
        T28 --> T30["S6-P2: Advisory AI Financial Analysis Adapter"]:::p2
        T29 & T30 --> T31["S6-P1: OpenAPI Specification & Postman Pack"]:::p1
        T31 --> T32["S6-P1: Final Backend Demonstration & Handover"]:::p1
    end
```

---

## 7. Six Weekly Sprint Plans (Day-by-Day Task Breakdown)

Every sprint spans exactly **3 working days**. Every task has a single owner, clear collaborators, effort estimate, verified requirement IDs, deliverables, and test criteria.

```text
Working Day Conventions:
- Day 1 (Planning & Core Domain/Persistence): 15-min sync, entity modeling, EF configurations, migration generation.
- Day 2 (Application Logic & API Wiring): CQRS commands/queries, FluentValidation, API controllers, authorization attributes.
- Day 3 (Testing, Integration & Hardening): Unit tests, integration tests with WebApplicationFactory, PR review, sprint demo.
```

---

### Sprint 1 — Foundation, Persistence & Security Baseline

- **Business Objective:** Establish a stable engineering and execution environment so all five team members can build, test, persist, and secure code without merge or schema collisions.
- **Technical Objective:** Install core NuGet packages, configure EF Core with SQL Server, set up MediatR pipeline behaviors, configure ASP.NET Core Identity with JWT bearer authentication, and deliver automated testing fixtures.
- **Sprint Goal:** A compiling, secure backend skeleton with a working database migration, JWT token issuance, and passing integration test fixtures.
- **In-Scope:** NuGet installations, Clean Architecture DI, Base Domain primitives, EF Core `FinoraDbContext`, initial migration, JWT authentication, `WebApplicationFactory` fixture.
- **Out-of-Scope:** Business entities (Leads, Invoices, Accounts).

#### Day 1 (Sprint 1, Day 1) — Package Setup, Base Primitives & DbContext Skeleton
- **Objective:** Install dependencies and create common domain primitives and database connection infrastructure.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S1-D1-001** | Install Core NuGet Packages across Projects | **Person A** | All | 4h | SRS-NFR-007 | Updated `.csproj` files | `Microsoft.EntityFrameworkCore.SqlServer`, `MediatR`, `FluentValidation`, `JwtBearer` cleanly restore across all projects. | Solution builds with 0 errors. |
| **FIN-S1-D1-002** | Base Domain Primitives (`Entity<T>`, `ValueObject`, `IAggregateRoot`) | **Person B** | Person A | 5h | DB-P-06, SRS-CQRS | Common base classes in `ERP.Domain/Common` | Domain classes support generic IDs, value object equality, and domain event collection. | Domain unit tests pass. |
| **FIN-S1-D1-003** | Decimal & Money Value Objects | **Person B** | Person D | 3h | DB-P-04, DEC-01 | `Money.cs`, `Currency.cs` | Implements exact decimal math with currency code; negative checks where invalid. | Unit tests for Money math. |
| **FIN-S1-D1-004** | Solution Folder Realignment & Scope Cleanup | **Person C** | Person A | 3h | DEC-05, SRS-FR | Cleaned folder structure | De-scoped `Meetings`/`Messages` folders removed; confirmed modules mapped. | Clean build verification. |
| **FIN-S1-D1-005** | EF Core `FinoraDbContext` & Connection String Wiring | **Person D** | Person B | 5h | DB-P-01..07 | `FinoraDbContext.cs`, `appsettings.Development.json` | DbContext registers with DI; connection string read securely from config. | DbContext instantiates via DI. |
| **FIN-S1-D1-006** | Test Harness & `WebApplicationFactory` Setup | **Person E** | Person A | 5h | SRS-NFR-014 | `CustomWebApplicationFactory.cs` in IntegrationTests | Integration test project boots in-memory web server and accesses test database. | Sanity test returns HTTP 200/404. |

#### Day 2 (Sprint 1, Day 2) — Pipeline Behaviors, Identity & Initial Migration
- **Objective:** Configure MediatR pipeline behaviors, ASP.NET Core Identity models, and create the baseline database migration.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S1-D2-001** | MediatR Validation & Logging Pipeline Behaviors | **Person A** | Person E | 5h | SRS-CQRS-001 | `ValidationBehavior.cs`, `LoggingBehavior.cs` | FluentValidation failures automatically map to formatted 400 Bad Request responses. | Pipeline unit test with dummy command. |
| **FIN-S1-D2-002** | ASP.NET Core Identity Entity Model (`ApplicationUser`, `Role`) | **Person B** | Person C | 5h | SRS-FR-001, DB-P | `ApplicationUser.cs`, `ApplicationRole.cs` | Models inherit IdentityUser/Role with Audit fields (`CreatedAt`, `CreatedBy`). | Model validation unit tests. |
| **FIN-S1-D2-003** | Initial Baseline EF Core Migration | **Person B** | Person D | 4h | DB-P-07 | `001_InitialCreate.cs` Migration | `dotnet ef migrations add InitialCreate` generates successfully and applies to SQL Server. | Migration executes cleanly against local DB. |
| **FIN-S1-D2-004** | Global Exception Handler Middleware | **Person C** | Person A | 4h | SRS-ERR-001 | `ExceptionHandlingMiddleware.cs` | Unhandled exceptions return standardized RFC 7807 ProblemDetails payload; no raw traces. | Controller exception test. |
| **FIN-S1-D2-005** | Audit Log Interceptor (`AuditableEntityInterceptor`) | **Person D** | Person B | 4h | SRS-AUD-001..004 | EF Core `SaveChangesInterceptor` | Automatically sets `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` on every insert/update. | Interceptor unit test. |
| **FIN-S1-D2-006** | Test Database Lifecycle & Test Fixture Configuration | **Person E** | Person B | 5h | SRS-NFR | Test fixture isolation | Test DB cleanly initializes and resets between integration test runs. | Fixture runs cleanly. |

#### Day 3 (Sprint 1, Day 3) — JWT Authentication, Security Integration & Hardening
- **Objective:** Finalize JWT generation, authentication middleware, and verify the secure baseline with automated tests.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S1-D3-001** | JWT Token Generation Service & Claims Principal Provider | **Person A** | Person C | 5h | SRS-AUTH-001..005 | `JwtTokenService.cs`, `ICurrentUser.cs` | Generates signed JWTs with User ID, Email, and Roles; resolves current user from HTTP context. | Unit tests for token generation & claims. |
| **FIN-S1-D3-002** | Secure API Pipeline Setup (`UseAuthentication`, `UseAuthorization`) | **Person A** | Person E | 3h | SRS-AUTHZ-007 | `Program.cs` auth configuration | Endpoints decorated with `[Authorize]` return 401 Unauthorized when unauthenticated. | Auth integration test. |
| **FIN-S1-D3-003** | Seed Data Infrastructure (System Admin & Default Roles) | **Person B** | Person D | 4h | SRS-FR-003 | `DatabaseSeeder.cs` | Automatically seeds system roles (`Admin`, `Finance`, `Sales`, `Manager`, `Employee`) on startup. | Seeding verification test. |
| **FIN-S1-D3-004** | Swagger Security Scheme Configuration (Bearer Auth) | **Person C** | Person A | 3h | API-Spec §30 | `SwaggerGen` Bearer setup | Swagger UI includes Authorize button allowing manual JWT entry and execution. | Visual & HTTP verification. |
| **FIN-S1-D3-005** | Baseline Security & Pipeline Integration Test Suite | **Person E** | All | 6h | SRS-NFR-014 | `AuthenticationIntegrationTests.cs` | Tests confirm: valid token allows 200, missing token returns 401, invalid role returns 403. | Automated xUnit test suite passes. |

---

### Sprint 2 — Identity, Organization & CRM Core

- **Business Objective:** Implement user authentication, organizational hierarchy (Departments, Employees), and commercial onboarding (Leads, Opportunities, Clients) to feed operational work.
- **Technical Objective:** Build CQRS slices for Auth, Organization, and CRM; generate EF Core mapping and migrations; apply validation rules; verify via integration tests.
- **Sprint Goal:** Complete commercial workflow: User logs in, creates a Lead, converts it to an Opportunity, and converts the Opportunity into a verified Client.
- **In-Scope:** Endpoints `E001`–`E005` (Auth), `E016`–`E028` (Org/Employees), `E029`–`E046` (CRM).
- **Out-of-Scope:** Contracts, Services, Invoicing.

#### Day 1 (Sprint 2, Day 1) — Authentication Slices & Department Hierarchy
- **Objective:** Implement user login/refresh endpoints and Department management.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S2-D1-001** | User Login & Refresh Token Command Handlers | **Person A** | Person C | 5h | SRS-FR-001, E001..003 | `LoginCommand.cs`, `AuthController.cs` | Valid credentials return JWT + Refresh Token; invalid credentials return 401. | Auth endpoint integration tests. |
| **FIN-S2-D1-002** | Department Domain Entity & EF Configuration | **Person B** | Person C | 4h | BR-FR-001, DB §3.2 | `Department.cs`, `DepartmentConfig.cs` | Department has unique Name, active flag, parent self-reference. | Entity unit test. |
| **FIN-S2-D1-003** | Department CQRS Slices (Create, Get, List) | **Person C** | Person B | 5h | SRS-ORG-001, E016..018 | Commands, Handlers, `DepartmentsController.cs` | Admin/HR can create and list departments; duplicate names rejected via FluentValidation. | Controller integration test. |
| **FIN-S2-D1-004** | Employee Domain Entity & User Association Model | **Person D** | Person B | 5h | BR-FR-002, DB §3.2 | `Employee.cs`, `EmployeeConfig.cs` | Unique EmployeeCode, unique WorkEmail, DepartmentId foreign key, 0..1 UserId. | Model integrity unit tests. |
| **FIN-S2-D1-005** | Identity & Organization Test Harness | **Person E** | Person A | 5h | SRS-FR-001..002 | Test data builders | Reusable builders for Users, Roles, and Departments in integration tests. | Test fixture execution. |

#### Day 2 (Sprint 2, Day 2) — Employee Directory & CRM Lead Management
- **Objective:** Finalize Employee onboarding and implement CRM Lead lifecycle.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S2-D2-001** | Employee Onboarding Command & Directory Query | **Person C** | Person A | 5h | SRS-ORG-003, E020..023 | `CreateEmployeeCommand.cs`, `EmployeesController.cs` | Creates employee, validates unique email/code; returns paginated employee directory. | Endpoint integration test. |
| **FIN-S2-D2-002** | Lead Domain Entity & Status Transitions | **Person B** | Person C | 4h | BR-FR-007..010, DB §3.3 | `Lead.cs`, `LeadStatus.cs` | Tracks New, Contacted, Qualified, Disqualified; enforces allowed transitions. | Domain state machine tests. |
| **FIN-S2-D2-003** | Lead CQRS Slices (Create, Update, Qualify) | **Person C** | Person E | 5h | SRS-CRM-001..004, E029..033 | Commands, Validators, `LeadsController.cs` | Sales can create lead, capture source/contact info; qualify transitions status. | Validation & controller tests. |
| **FIN-S2-D2-004** | CRM Database Migration (`Add_Org_CRM_Entities`) | **Person B** | Person D | 4h | DB §3.2..3.3 | Migration file | Generates migration for Departments, Employees, Leads, and Clients. | Migration applies to database. |
| **FIN-S2-D2-005** | Lead Lifecycle & Validation Test Suite | **Person E** | Person C | 5h | BR-FR-007..010 | `LeadLifecycleTests.cs` | Tests confirm: invalid email rejected, unauthorized user rejected, qualification allowed. | xUnit integration tests. |

#### Day 3 (Sprint 2, Day 3) — Opportunities & Client Onboarding Workflow
- **Objective:** Complete Opportunity management and Client conversion, and execute end-to-end CRM verification.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S2-D3-001** | Opportunity Entity & Pipeline Valuation | **Person B** | Person D | 4h | BR-FR-011..012, DB §3.3 | `Opportunity.cs`, `Stage.cs` | Tracks EstimatedValue (`decimal(18, 2)`), Stage, Probability, CloseDate. | Entity unit test. |
| **FIN-S2-D3-002** | Convert Lead to Opportunity Command | **Person C** | Person B | 5h | SRS-CRM-006, E034..038 | `ConvertLeadCommand.cs`, `OpportunitiesController.cs` | Converts Qualified lead into active Opportunity; records source traceability. | Conversion integration test. |
| **FIN-S2-D3-003** | Client Domain Entity & Onboarding Command | **Person D** | Person C | 5h | BR-FR-013..015, E040..043 | `Client.cs`, `ClientsController.cs` | Won opportunity converts to active Client; enforces unique TaxNumber/Code. | Client creation test. |
| **FIN-S2-D3-004** | CRM Ownership & Scoped Authorization Checks | **Person A** | Person C | 4h | SRS-AUTHZ-005 | Authorization requirement handlers | Sales reps access only assigned leads/clients unless supervisor/manager role. | Security test cases pass. |
| **FIN-S2-D3-005** | End-to-End CRM Onboarding Test Suite & PR Review | **Person E** | All | 6h | BRU-12 (Stage 1..3) | `CrmWorkflowIntegrationTests.cs` | Complete workflow test: Lead $\rightarrow$ Opportunity $\rightarrow$ Client verified. | E2E integration test passes. |

---

### Sprint 3 — Contracts, Services & Operations Management

- **Business Objective:** Bridge sales and delivery by enabling service catalog creation, binding client contracts, work assignments, and task tracking.
- **Technical Objective:** Implement Contracts and Operations domain models, EF Core configurations, task status state machine, and timesheet logging.
- **Sprint Goal:** Operational delivery chain working: Create contract from client, assign services, create tasks for employees, and log timesheets against tasks.
- **In-Scope:** Endpoints `E047`–`E068` (Contracts & Services), `E069`–`E086` (Assignments & Tasks), `E095`–`E101` (Timesheets).
- **Out-of-Scope:** Invoicing generation, payments, journal entries.

#### Day 1 (Sprint 3, Day 1) — Services Catalog & Contract Aggregate Root
- **Objective:** Model Service offerings and formal legal client contracts.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S3-D1-001** | Service Catalog Entity & Management Endpoints | **Person C** | Person B | 5h | BR-FR-016..018, E047..050 | `Service.cs`, `ServicesController.cs` | CRUD for services (Accounting, Audit, Tax, Consulting); default billing rates. | Service CRUD integration tests. |
| **FIN-S3-D1-002** | Contract Aggregate Root & ContractLine Items | **Person B** | Person D | 5h | BR-FR-019..022, DB §3.4 | `Contract.cs`, `ContractLine.cs` | Contract links to Client; stores TotalValue, StartDate, EndDate, billing terms. | Aggregate invariant unit tests. |
| **FIN-S3-D1-003** | Contract Lifecycle Commands (Create, Submit, Activate) | **Person C** | Person A | 5h | SRS-OPS-001..003, E051..055 | Commands, `ContractsController.cs` | Enforces Draft $\rightarrow$ Active transition; activates only if Client is Active. | Lifecycle integration tests. |
| **FIN-S3-D1-004** | Contract Financial Verification & Precision Constraints | **Person D** | Person B | 4h | DB-P-04, DEC-01 | EF Core precision configurations | Validates Contract TotalValue equals sum of contract line values. | Calculation unit test. |
| **FIN-S3-D1-005** | Contract Integration Test Fixture Setup | **Person E** | Person C | 5h | SRS-OPS-004 | Test fixtures for Contracts | Automates creation of clients and contracted services for downstream tests. | Fixture validation. |

#### Day 2 (Sprint 3, Day 2) — Assignments & Task Management Engine
- **Objective:** Enable project managers to allocate contracts to teams and track task delivery.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S3-D2-001** | Assignment Entity & Manager Allocation Slices | **Person C** | Person B | 5h | BR-FR-023..025, E069..072 | `Assignment.cs`, `AssignmentsController.cs` | Links Contract to responsible Manager and delivery team; tracks overall delivery. | Assignment creation test. |
| **FIN-S3-D2-002** | Task Aggregate Root & Status State Machine | **Person B** | Person C | 5h | BR-FR-026..030, DB §3.5 | `Task.cs`, `TaskStatus.cs` | Statuses: Backlog, Todo, InProgress, Review, Completed, Blocked. Enforces valid flow. | State transition unit tests. |
| **FIN-S3-D2-003** | Task Allocation & Status Update Commands | **Person C** | Person E | 5h | SRS-OPS-006..010, E073..078 | `TasksController.cs` endpoints | Assigns tasks to active employees; assigned employee or manager updates status. | Endpoint authorization tests. |
| **FIN-S3-D2-004** | Operations Database Migration (`Add_Contracts_Operations`) | **Person B** | Person D | 4h | DB §3.4..3.5 | Migration file | Generates schema for Contracts, ContractLines, Assignments, and Tasks. | Migration executes cleanly. |
| **FIN-S3-D2-005** | Task Allocation & State Machine Test Suite | **Person E** | Person B | 5h | BR-FR-028..030 | `TaskLifecycleTests.cs` | Verifies: inactive employees cannot receive tasks; invalid status transitions rejected. | Unit & integration tests pass. |

#### Day 3 (Sprint 3, Day 3) — Timesheets Logging & Operational Workflow Verification
- **Objective:** Allow employees to log billable hours and verify the operational workflow end-to-end.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S3-D3-001** | Timesheet Entity & Work Logging Command | **Person D** | Person C | 5h | BR-FR-031..035, E095..098 | `Timesheet.cs`, `TimesheetsController.cs` | Logs billable/non-billable hours against active tasks; prevents future-date logging. | Timesheet validation tests. |
| **FIN-S3-D3-002** | Timesheet Approval by Assignment Manager | **Person C** | Person A | 4h | SRS-OPS-012, E099..101 | `ApproveTimesheetCommand.cs` | Only designated assignment manager can approve submitted timesheets. | Authorization test. |
| **FIN-S3-D3-003** | Operations Role-Based Authorization Hardening | **Person A** | Person C | 4h | SRS-AUTHZ-006 | Scoped handlers | Employees can only view own tasks and timesheets; managers view department. | Security test cases pass. |
| **FIN-S3-D3-004** | Document Metadata Attachment Slices (Lightweight) | **Person B** | Person C | 4h | SRS-DOC-001..003, E087..090 | `Document.cs`, `DocumentsController.cs` | Links uploaded document metadata (fileName, fileType, hash) to Tasks/Contracts. | Document link integration test. |
| **FIN-S3-D3-005** | End-to-End Operational Workflow Integration Suite | **Person E** | All | 6h | BRU-12 (Stage 4..8) | `OperationsWorkflowTests.cs` | Verifies: Client $\rightarrow$ Contract $\rightarrow$ Assignment $\rightarrow$ Task $\rightarrow$ Approved Timesheet. | E2E integration test passes. |

---

### Sprint 4 — Billing, Payments & Expense Tracking

- **Business Objective:** Generate authoritative client invoices from completed contracts/tasks, process incoming payments, handle allocations, and record operational expenses.
- **Technical Objective:** Build Invoicing aggregate with precise rounding math, sequential numbering, payment allocation engine, and concurrency checks.
- **Sprint Goal:** Full financial settlement: Generate an invoice, approve it, record a payment, allocate it, and update the invoice balance to Paid.
- **In-Scope:** Endpoints `E102`–`E115` (Invoices), `E116`–`E120` (Payments), `E121`–`E131` (Expenses).
- **Out-of-Scope:** General ledger journal entries, trial balance generation.

#### Day 1 (Sprint 4, Day 1) — Invoicing Aggregate Root & Math Engine
- **Objective:** Model Invoices and implement strict decimal arithmetic for line items, taxes, and totals.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S4-D1-001** | Invoice Aggregate Root & InvoiceLine Items | **Person D** | Person B | 5h | BR-FR-036..040, DB §3.7 | `Invoice.cs`, `InvoiceLine.cs` | Links to Client & Contract; stores IssueDate, DueDate, Subtotal, TaxAmount, TotalAmount. | Invariant unit tests. |
| **FIN-S4-D1-002** | Invoice Arithmetic Engine & Precision Rules | **Person D** | Person E | 5h | BRU-02, DEC-01 | Calculation methods in Domain | $\text{Total} = \sum (\text{Qty} \times \text{Rate}) + \text{Tax}$; zero line amounts prohibited; rounding matches currency standard. | 15+ rounding & math edge-case tests. |
| **FIN-S4-D1-003** | Sequential Invoice Number Generator Service | **Person B** | Person A | 4h | SRS-INV-003 | `IInvoiceNumberGenerator.cs` | Generates contiguous, non-reusable invoice numbers (`INV-YYYY-XXXXX`) safely under concurrency. | Concurrency unit test. |
| **FIN-S4-D1-004** | Create & Draft Invoice CQRS Command | **Person C** | Person D | 4h | SRS-INV-001, E102..104 | `CreateInvoiceCommand.cs`, `InvoicesController.cs` | Finance user can draft an invoice for active client; validates lines $\ge 1$. | Controller integration test. |
| **FIN-S4-D1-005** | Invoicing Calculation & Boundary Test Suite | **Person E** | Person D | 5h | BRU-02, SRS-INV | `InvoiceMathUnitTests.cs` | Verifies edge cases: fractional tax rates, zero totals, negative line values rejected. | xUnit unit tests pass. |

#### Day 2 (Sprint 4, Day 2) — Invoice Lifecycle & Payment Ingestion Engine
- **Objective:** Implement invoice approval, issuing, payment recording, and balance updates.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S4-D2-001** | Invoice Status Lifecycle (Draft $\rightarrow$ Approved $\rightarrow$ Issued $\rightarrow$ Paid) | **Person D** | Person C | 5h | BR-FR-041..044, E105..108 | Status commands, `InvoiceStatus.cs` | Issued invoices become immutable; status changes only via verified payment or cancellation. | Lifecycle unit & integration tests. |
| **FIN-S4-D2-002** | Payment Aggregate Root & Payment Allocation Model | **Person B** | Person D | 5h | BR-FR-045..048, DB §3.8 | `Payment.cs`, `PaymentAllocation.cs` | Payment records Amount, Method (Bank, Cash, Cheque), Reference; links allocations to Invoices. | Entity unit test. |
| **FIN-S4-D2-003** | Record & Allocate Payment Command | **Person D** | Person A | 5h | SRS-PAY-001..005, E116..120 | `RecordPaymentCommand.cs`, `PaymentsController.cs` | Allocates payment to invoice; partial payments update balance; over-allocation strictly rejected. | Payment allocation test. |
| **FIN-S4-D2-004** | Billing & Payments Database Migration (`Add_Billing_Payments`) | **Person B** | Person D | 4h | DB §3.7..3.8 | Migration file | Generates schema with indexes on ClientId, InvoiceNumber, Status. | Migration applies to database. |
| **FIN-S4-D2-005** | Payment Allocation Edge-Case Test Suite | **Person E** | Person D | 5h | BR-FR-049..050 | `PaymentAllocationTests.cs` | Tests confirm: partial payments reduce balance; exact payment sets Paid; overpayment rejected. | xUnit test suite passes. |

#### Day 3 (Sprint 4, Day 3) — Operational Expenses & Financial Settlement Integration
- **Objective:** Implement business expense recording and execute the complete billing-to-payment integration test.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S4-D3-001** | Expense Category & Expense Entity Implementation | **Person C** | Person B | 5h | BR-FR-051..054, E121..125 | `Expense.cs`, `ExpensesController.cs` | Captures Date, Category, Amount, Vendor, Employee link; optional link to Client/Contract. | Expense CRUD tests. |
| **FIN-S4-D3-002** | Expense Approval Workflow by Finance | **Person D** | Person C | 4h | SRS-EXP-004, E126..128 | `ApproveExpenseCommand.cs` | Submitted expenses must be approved by Finance user before reimbursement. | Approval integration test. |
| **FIN-S4-D3-003** | Financial Concurrency & Optimistic Locking Configuration | **Person A** | Person B | 4h | SRS-NFR-005, DB-P-06 | RowVersion configuration in EF | Concurrency token on Invoices and Payments prevents lost updates during simultaneous writes. | Concurrency conflict test. |
| **FIN-S4-D3-004** | Finance Role Authorization Hardening | **Person A** | Person D | 4h | SRS-AUTHZ-003 | Finance policy enforcement | Only users with `Finance` role can approve invoices, record payments, and approve expenses. | Security test cases pass. |
| **FIN-S4-D3-005** | Complete Billing & Settlement Integration Test Suite | **Person E** | All | 6h | BRU-12 (Stage 9..10) | `BillingWorkflowIntegrationTests.cs` | Verifies full chain: Contract $\rightarrow$ Invoice drafted $\rightarrow$ Approved $\rightarrow$ Issued $\rightarrow$ Paid. | E2E integration test passes. |

---

### Sprint 5 — Accounting Core, General Ledger & Financial Reporting

- **Business Objective:** Build the single source of financial truth: Chart of Accounts, Journal Entries with deterministic double-entry balancing ($\sum D = \sum C$), automated posting from invoices/payments, and core financial reports.
- **Technical Objective:** Implement double-entry aggregate validation, immutable ledger records, auto-posting event handlers, and optimized reporting queries.
- **Sprint Goal:** Complete accounting integrity: Invoices and payments automatically generate balanced journal entries; trial balance and income statement generate accurately.
- **In-Scope:** Endpoints `E132`–`E155` (Accounting & Journal Entries), `E156`–`E165` (Financial Reports).
- **Out-of-Scope:** Real-time push notifications, external AI integrations.

#### Day 1 (Sprint 5, Day 1) — Chart of Accounts & General Ledger Domain Model
- **Objective:** Model the financial Chart of Accounts and General Ledger structure.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S5-D1-001** | Account Entity & Chart of Accounts Hierarchy | **Person D** | Person B | 5h | BR-FR-057..059, DB §3.10 | `Account.cs`, `AccountType.cs` | Standard classifications: Asset, Liability, Equity, Revenue, Expense; unique AccountCode. | Entity unit tests. |
| **FIN-S5-D1-002** | Default Standard Chart of Accounts Seeder | **Person D** | Person B | 4h | SRS-ACC-002 | `AccountSeeder.cs` | Seeds default accounts (Accounts Receivable, Bank, Revenue, Tax Payable, Accounts Payable). | Seed verification test. |
| **FIN-S5-D1-003** | Chart of Accounts CQRS Slices (List, Get, Create) | **Person C** | Person D | 5h | SRS-ACC-004, E132..136 | Commands, `AccountsController.cs` | Finance user can view chart of accounts with current debit/credit balances. | Controller integration test. |
| **FIN-S5-D1-004** | Journal Entry Aggregate Root & Line Item Model | **Person B** | Person D | 5h | BR-FR-060..062, DB §3.10 | `JournalEntry.cs`, `JournalEntryLine.cs` | Entry contains EntryNumber, Date, Description, Status (Draft, Posted); Lines link to Accounts. | Model validation unit tests. |
| **FIN-S5-D1-005** | Accounting Test Harness & Account Builders | **Person E** | Person D | 5h | SRS-ACC-001 | Test data fixtures | Prepares test ledger accounts and baseline balances for integration tests. | Test fixture execution. |

#### Day 2 (Sprint 5, Day 2) — Double-Entry Balancing Engine & Auto-Posting
- **Objective:** Implement the double-entry invariant validator and automated posting from business operations.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S5-D2-001** | Deterministic Double-Entry Balancing Engine | **Person D** | Person B | 5h | BRU-01, DEC-04, SRS-JE-002 | `.Post()` method in `JournalEntry.cs` | Strictly asserts $\sum \text{Debits} == \sum \text{Credits}$ and $\text{Lines} \ge 2$; throws exception if unbalanced. | 10+ balancing unit tests. |
| **FIN-S5-D2-002** | Manual Journal Entry Commands (Create, Post) | **Person D** | Person C | 5h | SRS-JE-004..006, E137..141 | Commands, `JournalEntriesController.cs` | Finance user creates manual adjusting entry; posting permanently locks lines from edits. | Endpoint integration tests. |
| **FIN-S5-D2-003** | Automated Journal Entry Generation from Invoices | **Person A** | Person D | 5h | BRU-06, SRS-JE-003 | `InvoiceIssuedEventHandler.cs` | Issuing an invoice automatically generates and posts: Debit Accounts Receivable, Credit Revenue. | Domain event integration test. |
| **FIN-S5-D2-004** | Automated Journal Entry Generation from Payments | **Person A** | Person D | 4h | BRU-06, SRS-JE-003 | `PaymentReceivedEventHandler.cs` | Receiving a payment automatically posts: Debit Bank/Cash, Credit Accounts Receivable. | Domain event integration test. |
| **FIN-S5-D2-005** | Accounting Database Migration (`Add_Accounting_Ledger`) | **Person B** | Person D | 4h | DB §3.10 | Migration file | Generates schema with non-negative constraints on Debit/Credit and indexes. | Migration applies cleanly. |
| **FIN-S5-D2-006** | Double-Entry Balancing Invariant Test Suite | **Person E** | Person D | 6h | BRU-01, SRS-JE | `DoubleEntryInvariantTests.cs` | Comprehensive testing: unbalanced entries rejected, 1-line entries rejected, precision verified. | xUnit test suite passes. |

#### Day 3 (Sprint 5, Day 3) — General Ledger Queries & Financial Statements
- **Objective:** Build Trial Balance, Income Statement, and Accounts Receivable Aging queries.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S5-D3-001** | Trial Balance Generation Query | **Person D** | Person E | 5h | BR-FR-066..068, E156 | `GetTrialBalanceQuery.cs`, `ReportsController.cs` | Aggregates all posted journal entries; proves total debits equal total credits across all accounts. | Query accuracy tests. |
| **FIN-S5-D3-002** | Income Statement (P&L) Query | **Person D** | Person C | 5h | BR-FR-069..070, E157 | `GetIncomeStatementQuery.cs` | Computes Total Revenue minus Total Expenses over specified date range; derives Net Income. | Statement math tests. |
| **FIN-S5-D3-003** | Accounts Receivable (AR) Aging Query | **Person C** | Person D | 5h | BR-FR-071, E158 | `GetArAgingQuery.cs` | Buckets outstanding invoice balances: Current, 1–30 days, 31–60 days, 61–90 days, 90+ days. | AR aging calculation tests. |
| **FIN-S5-D3-004** | Accounting Transaction Atomicity Hardening | **Person A** | Person B | 4h | SRS-INT-001, DB-P-02 | EF Core ExecutionStrategy & Transactions | Business operation + journal entry generation executes within single atomic database transaction. | Rollback failure tests. |
| **FIN-S5-D3-005** | Financial Integrity & Reporting Regression Suite | **Person E** | All | 6h | BRU-12 (Stage 11..13) | `FinancialReportingIntegrationTests.cs` | Verifies: Invoice + Payment post to ledger and reflect immediately in Trial Balance and P&L. | E2E integration test passes. |

---

### Sprint 6 — System Hardening, Integration, Audit & Delivery

- **Business Objective:** Conduct end-to-end regression testing, audit logging verification, advisory AI simulation, complete technical documentation, and deliver the final backend release.
- **Technical Objective:** Verify all security boundaries, ensure 0 critical bugs, complete OpenAPI documentation and Postman collections, and prepare the final presentation.
- **Sprint Goal:** Production-ready backend: Full end-to-end business lifecycle executes without error, documented via Swagger/Postman, accompanied by a clean runbook.
- **In-Scope:** Full lifecycle E2E regression, Audit logging interceptors, Advisory AI simulation adapter, OpenAPI/Postman exports, README/Runbook.
- **Out-of-Scope:** Complex real-time chat, external paid services.

#### Day 1 (Sprint 6, Day 1) — Audit Logging Interceptors & Security Audit
- **Objective:** Enforce tamper-proof audit trails for all sensitive operations and execute a security review.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S6-D1-001** | Database Audit Trail Persistence (`AuditLog` Entity) | **Person B** | Person D | 5h | BR-FR-078..082, DB §3.12 | `AuditLog.cs`, `AuditLogConfig.cs` | Captures EntityName, Action (Insert, Update, Delete), PrimaryKey, OldValues, NewValues, Timestamp, UserId. | Audit logging unit tests. |
| **FIN-S6-D1-002** | Security & Authorization Review Across All Endpoints | **Person A** | Person E | 5h | SRS-AUTHZ-007 | Controller security audit | Every controller verified to have explicit `[Authorize]` or `[AllowAnonymous]`; no open holes. | Security scan tests. |
| **FIN-S6-D1-003** | Audit Log Review API Query | **Person C** | Person B | 4h | SRS-AUD-005, E176..177 | `GetAuditLogsQuery.cs`, `AuditController.cs` | Admin can filter audit entries by date range, entity type, and user ID. | Query integration test. |
| **FIN-S6-D1-004** | Database Index & Performance Tuning Migration | **Person B** | Person A | 4h | SRS-NFR-001 | Migration with indexes | Indexes on all foreign keys, status fields, and financial query columns. | Query performance check. |
| **FIN-S6-D1-005** | Security Penetration & Permission Bypass Test Suite | **Person E** | Person A | 6h | SRS-NFR-014 | `SecurityAuditTests.cs` | Tests confirm: Employees cannot post journals, Sales cannot approve payments, invalid tokens rejected. | Automated security tests pass. |

#### Day 2 (Sprint 6, Day 2) — Advisory AI Adapter & System Integration
- **Objective:** Implement the read-only AI financial analysis adapter and run full regression testing.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S6-D2-001** | Advisory AI Service Interface & Simulation Adapter | **Person A** | Person D | 5h | BRU-08..10, SRS-AI-001..009 | `IAiAnalysisService.cs`, `LocalAiAnalysisService.cs` | Read-only adapter computes financial ratio commentary and anomaly warnings from ledger figures. | AI adapter unit tests. |
| **FIN-S6-D2-002** | AI Financial Analysis API Endpoint | **Person C** | Person A | 4h | SRS-AI-005, E182..185 | `AiController.cs` | CEO/Finance can request executive financial summary; response marked as advisory. | Controller integration test. |
| **FIN-S6-D2-003** | End-to-End Master Lifecycle Integration Test Suite | **Person E** | All | 6h | BRU-12 Complete Lifecycle | `MasterLifecycleE2ETests.cs` | Single automated test executes complete 14-stage lifecycle from Lead to Financial Statements. | Full test suite passes. |
| **FIN-S6-D2-004** | Swagger / OpenAPI Documentation Enrichment | **Person D** | Person C | 4h | SRS-API-001 | XML doc comments on all DTOs | Swagger UI displays parameter descriptions, sample request bodies, and expected response codes. | OpenAPI JSON validation. |
| **FIN-S6-D2-005** | Full Regression Execution & Defect Clearance | **Person E** | All | 5h | All Requirements | Defect log & test report | Run entire test suite (Unit + Integration); 100% pass rate; 0 critical defects. | Test runner execution. |

#### Day 3 (Sprint 6, Day 3) — Final Handover, Postman Export & Delivery
- **Objective:** Package the release artifacts, verify deployment readiness, and conduct the final handover demonstration.

| Task ID | Task Name | Owner | Collab | Est | Ref | Deliverable | Acceptance Criteria | Testing |
| :---: | :--- | :---: | :---: | :---: | :---: | :--- | :--- | :--- |
| **FIN-S6-D3-001** | Postman Collection & Environment Export | **Person E** | Person A | 5h | API Spec §1..§33 | `FINORA.postman_collection.json` | Complete collection covering all MVP endpoints with pre-request auth scripts and assertions. | Collection runner passes 100%. |
| **FIN-S6-D3-002** | Backend Runbook & Setup Guide (`README.md` Update) | **Person A** | Person B | 5h | Project Handover | Updated root `README.md` | Step-by-step instructions for database setup, migrations, user secrets, and running tests. | Clean clone validation test. |
| **FIN-S6-D3-003** | Database Mapping & Design Documentation Finalization | **Person B** | Person C | 4h | `Database-Mapping.md`, `Class-Diagram.md` | Populated design documents | Fills empty design markdown files with actual table relationships and aggregate classes. | Review against actual code. |
| **FIN-S6-D3-004** | Final Release Build & Quality Audit | **Person A** | All | 4h | Release Readiness | Release binaries | `dotnet build -c Release` produces 0 errors and 0 warnings; all tests pass. | Clean Release compilation. |
| **FIN-S6-D3-005** | Final Team Demonstration & Handover Presentation | All | All | 6h | Project Objectives | Final project demonstration | Live walk-through of complete financial workflow: Lead $\rightarrow$ Contract $\rightarrow$ Invoice $\rightarrow$ Ledger $\rightarrow$ Reports. | Stakeholder & team sign-off. |

---

## 8. Complete Task Allocation & Effort Matrix

### Task Distribution by Member & Sprint

| Sprint | Person A (Lead/Arch) | Person B (Database/Domain) | Person C (CRM/Operations) | Person D (Finance/Accounting) | Person E (QA/Integration) | Sprint Total Tasks |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Sprint 1** | FIN-S1-D1-001, D2-001, D3-001, D3-002 | FIN-S1-D1-002, D1-003, D2-002, D2-003, D3-003 | FIN-S1-D1-004, D2-004, D3-004 | FIN-S1-D1-005, D2-005 | FIN-S1-D1-006, D2-006, D3-005 | **17 Tasks** |
| **Sprint 2** | FIN-S2-D1-001, D3-004 | FIN-S2-D1-002, D2-002, D2-004, D3-001 | FIN-S2-D1-003, D2-001, D2-003, D3-002 | FIN-S2-D1-004, D3-003 | FIN-S2-D1-005, D2-005, D3-005 | **15 Tasks** |
| **Sprint 3** | FIN-S3-D3-003 | FIN-S3-D1-002, D2-002, D2-004, D3-004 | FIN-S3-D1-001, D1-003, D2-001, D2-003, D3-002 | FIN-S3-D1-004, D3-001 | FIN-S3-D1-005, D2-005, D3-005 | **15 Tasks** |
| **Sprint 4** | FIN-S4-D3-003, D3-004 | FIN-S4-D1-003, D2-002, D2-004 | FIN-S4-D1-004, D3-001 | FIN-S4-D1-001, D1-002, D2-001, D2-003, D3-002 | FIN-S4-D1-005, D2-005, D3-005 | **15 Tasks** |
| **Sprint 5** | FIN-S5-D2-003, D2-004, D3-004 | FIN-S5-D1-004, D2-005 | FIN-S5-D1-003, D3-003 | FIN-S5-D1-001, D1-002, D2-001, D2-002, D3-001, D3-002 | FIN-S5-D1-005, D2-006, D3-005 | **16 Tasks** |
| **Sprint 6** | FIN-S6-D1-002, D2-001, D3-002, D3-004 | FIN-S6-D1-001, D1-004, D3-003 | FIN-S6-D1-003, D2-002 | FIN-S6-D2-004 | FIN-S6-D1-005, D2-003, D2-005, D3-001 | **15 Tasks** |
| **Total** | **15 Primary Tasks** | **20 Primary Tasks** | **18 Primary Tasks** | **18 Primary Tasks** | **22 Primary Tasks** | **93 Tasks Total** |

### Team Workload & Effort Summary

| Team Member | S1 Effort | S2 Effort | S3 Effort | S4 Effort | S5 Effort | S6 Effort | Total Effort | Primary Responsibilities |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **Person A (Lead/Arch)** | 17h | 9h | 4h | 8h | 14h | 19h | **71h Direct** + 40h PR Reviews = **111h** | Architecture, DI, Security, Pipeline, PR Reviews |
| **Person B (Database/Domain)** | 21h | 17h | 19h | 14h | 9h | 13h | **93h Direct** + 20h Collab = **113h** | Entities, ValueObjects, EF Configurations, Migrations |
| **Person C (CRM/Operations)** | 10h | 19h | 24h | 9h | 10h | 9h | **81h Direct** + 30h Collab = **111h** | CRM, Contracts, Assignments, Tasks, Timesheets |
| **Person D (Finance/Accounting)** | 9h | 10h | 9h | 24h | 30h | 4h | **86h Direct** + 26h Collab = **112h** | Invoicing, Payments, Journal Entries, Ledger, Reports |
| **Person E (QA/Integration)** | 16h | 16h | 16h | 15h | 17h | 28h | **108h Direct** + 8h Collab = **116h** | Unit & Integration Test Suites, Postman, Security Audits |

*Note: Available capacity is 117 hours per member (18 days × 6.5 hours). All members are realistically loaded between 111h and 116h, leaving appropriate buffers for daily syncs, triage, and bug fixes.*

---

## 9. QA, Test Strategy & Verification Plan

Testing is integrated into every day of every sprint. Features are not marked complete without passing tests.

```text
Testing Pyramid & Allocation:
├── Unit Tests (Fast, In-Memory): Domain invariants, math calculators, state machines, validators.
├── Integration Tests (WebApplicationFactory + Real SQL Engine): API endpoints, EF persistence, JWT authorization.
└── Security & Edge-Case Tests: Over-allocation, unbalanced journals, token tampering, permission elevation.
```

### Critical Financial Test Cases (Zero-Tolerance Rules)

| Test ID | Target Component | Invariant / Rule Verified | Input Condition | Expected Result | Pass Criteria |
| :---: | :--- | :--- | :--- | :--- | :--- |
| **TC-FIN-001** | `JournalEntry.Post()` | Debits must strictly equal Credits ($\sum D = \sum C$) | Debits = 1000.00, Credits = 999.99 | Throws `UnbalancedJournalEntryException` | Status remains Draft; no database commit. |
| **TC-FIN-002** | `JournalEntry.Post()` | Entry must contain at least 2 distinct lines | Debits = 500.00 (1 line) | Throws `InvalidJournalEntryException` | Rejects single-legged entry. |
| **TC-FIN-003** | `Invoice.CalculateTotals()` | Line items must calculate accurately without rounding drift | 3 lines with fractional tax rates | Subtotal + Tax == TotalAmount exactly | Precision matches currency standard to 2 decimals. |
| **TC-FIN-004** | `Payment.Allocate()` | Payments cannot over-allocate beyond invoice balance | Invoice balance = 500.00, Payment = 600.00 | Throws `PaymentOverAllocationException` | Allocation rejected; balance unchanged. |
| **TC-FIN-005** | `Payment.Allocate()` | Exact payment transitions Invoice to Paid | Invoice balance = 500.00, Payment = 500.00 | Remaining balance == 0.00 | Invoice status updates to `Paid`. |
| **TC-FIN-006** | `TrialBalanceQuery` | Total general ledger debits must balance total credits | All posted transactions | Total Debits == Total Credits | Difference == 0.0000 across all accounts. |
| **TC-SEC-001** | Auth Filter | Protected endpoints reject missing or expired tokens | Request without Authorization header | HTTP 401 Unauthorized | Response contains standard ProblemDetails. |
| **TC-SEC-002** | Role Authorization | Financial posting restricted to Finance role | Employee token invokes `POST /api/v1/journal-entries` | HTTP 403 Forbidden | Request rejected before handler invocation. |

---

## 10. Risk Register & Mitigation Strategy

| Risk ID | Description | Severity | Likelihood | Impacted Sprints | Proactive Mitigation Strategy | Contingency Plan |
| :---: | :--- | :---: | :---: | :---: | :--- | :--- |
| **RSK-01** | **Scope Overrun:** 205 endpoints cannot be completed in 18 days. | **Critical** | **High** | S1–S6 | Implement strict MoSCoW prioritization: build ~75 core MVP endpoints covering the essential business chain. | Defer optional modules (AI, Redis, Real-time Chat) to post-graduation backlog. |
| **RSK-02** | **Double-Entry Inconsistency:** Partial ledger postings or rounding errors corrupt balance. | **Critical** | **Medium** | S4–S5 | Model `JournalEntry` as strict aggregate root enforcing $\sum D = \sum C$; execute transactions within single atomic DbContext commit. | Automated trial balance check runs during test teardown to detect discrepancies. |
| **RSK-03** | **Merge & Migration Collisions:** Multiple devs editing DbContext create conflicting migrations. | **High** | **High** | S1–S5 | Centralize migration creation exclusively under Person B (Database Lead). Other devs propose entity models via PRs. | Roll back to clean migration baseline; regenerate consolidated migration. |
| **RSK-04** | **Unauthenticated / Insecure API Endpoints:** Missing authorization checks expose financial data. | **High** | **Medium** | S2–S6 | Global fallback policy requiring authenticated users; automated security integration tests verify 401/403. | Person A performs mandatory security audit on all controller PRs. |
| **RSK-05** | **Absence of Paid External AI Provider:** External API keys unavailable or cost-prohibitive. | **Medium** | **High** | S6 | Implement `IAiAnalysisService` with a deterministic local rule-based simulation adapter. | Demonstrates AI advisory architecture without external runtime dependencies. |
| **RSK-06** | **Developer Absence / Capacity Loss:** Member unavailable during 3-day sprint. | **High** | **Medium** | S2–S5 | Pair each specialty (Person A backs up C; Person B backs up D; Person E supports all). | Adjust daily scope using explicit P1/P2 task priorities. |

---

## 11. Git Workflow & Collaboration Conventions

To prevent merge conflicts and maintain a clean commit history across the 5 developers:

### Branching Strategy
- **`main`**: Protected production-ready branch. Never commit directly to `main`. Requires passing CI build and 1 approval.
- **`develop`**: Integration branch for current sprint.
- **Feature Branches**: Branch from `develop` using strict naming:
  - `feat/S{sprint}-D{day}-{short-description}` (e.g., `feat/S2-D1-department-crud`)
  - `fix/S{sprint}-{issue-description}` (e.g., `fix/S4-invoice-tax-rounding`)
  - `test/S{sprint}-{test-suite}` (e.g., `test/S5-ledger-balancing`)

### Pull Request & Review Protocol
1. **Size Limit:** Pull requests must not exceed 400 lines of code change (excluding generated migration designer files).
2. **Review Ownership:** 
   - Architecture/API changes reviewed by **Person A**.
   - Database/Entity changes reviewed by **Person B**.
   - Test suites reviewed by **Person E**.
3. **Checklist Before Merge:**
   - Solution builds with **0 errors and 0 warnings** (`dotnet build --no-incremental`).
   - All xUnit tests pass (`dotnet test`).
   - FluentValidation and XML documentation included for public contracts.

---

## 12. Definition of Done (DoD)

A task or feature slice is considered **Done** and eligible for sprint review only when:

1. **Requirements Fulfilled:** Code implements the exact business behavior specified by the referenced `SRS-FR-xxx` / `BR-FR-xxx` IDs.
2. **Domain Invariants Enforced:** Business rules (e.g., positive monetary amounts, status state machines, double-entry balancing) are verified.
3. **Validation Implemented:** Commands and queries have corresponding FluentValidation rules covering required fields, string lengths, and ranges.
4. **Security Applied:** Controllers and endpoints have explicit `[Authorize]` attributes with required roles or policies.
5. **Automated Tests Passing:**
   - Unit tests cover domain logic and edge cases.
   - Integration tests verify endpoint HTTP status codes (200/201/400/401/403/404).
6. **Code Reviewed:** Pull request approved by the designated technical owner.
7. **Zero Regression:** Existing test suite remains 100% green without breaking changes to existing endpoints.
8. **Swagger Documented:** Action methods have XML comments defining summaries and expected response codes.

---

## 13. Documentation Backlog & Deliverables

| Documentation Deliverable | Current Status | Action in Plan | Target Sprint | Responsible Owner |
| :--- | :---: | :--- | :---: | :---: |
| **`Plan.md` (Master Plan)** | **Replaced** | Replaced with this comprehensive 6-sprint, 18-day plan. | Sprint 1 | Person A |
| **`Database-Mapping.md`** | Empty (0 bytes) | Transcribe the 5 mapping diagrams in `Documentation/03-Database/Mapping/` into markdown tables. | Sprint 6, Day 3 | Person B |
| **`Class-Diagram.md`** | Empty (0 bytes) | Generate Mermaid class diagrams for core aggregates (Invoice, JournalEntry, Contract, Client). | Sprint 6, Day 3 | Person B |
| **API Specification (OpenAPI/Swagger)** | Documented | Keep code attributes synchronized with `FINORA-API-Specification.md`. | S1–S6 Continuous | Person D / Person C |
| **Postman Test Collection** | Missing | Export complete environment and collection covering all MVP endpoints. | Sprint 6, Day 3 | Person E |
| **Backend Deployment Runbook** | Draft in Architecture | Write clear step-by-step setup guide in root `README.md`. | Sprint 6, Day 3 | Person A |

---

## 14. Final Acceptance & Handover Criteria

The FINORA backend graduation project will be considered complete and ready for evaluation when:

1. **Working Core Lifecycle:** A live demonstration successfully executes the entire connected sequence:
   $$\text{Lead} \rightarrow \text{Opportunity} \rightarrow \text{Client} \rightarrow \text{Contract} \rightarrow \text{Assignment} \rightarrow \text{Task} \rightarrow \text{Timesheet} \rightarrow \text{Invoice} \rightarrow \text{Payment} \rightarrow \text{Journal Entry} \rightarrow \text{Ledger} \rightarrow \text{Reports}$$
2. **Mathematical Ledger Balancing:** The Trial Balance query computes $\sum \text{Debits} == \sum \text{Credits}$ across all general ledger entries with zero variance.
3. **Zero Critical Vulnerabilities:** Authentication is strictly enforced across all business endpoints; unauthorized access is rejected with HTTP 401/403.
4. **Automated Test Evidence:** Test runner passes 100% of the test suite (at least 75+ automated unit and integration tests).
5. **Clean Compilation:** Solution compiles in Release mode with 0 errors and 0 warnings on .NET 8.0 SDK.