# FINORA — 2-Month Backend & Testing Implementation Plan

| Item | Value |
| --- | --- |
| Project | FINORA — AI-Powered Financial ERP System (graduation project) |
| Phase | Backend + QA only (no frontend) |
| Duration | 8 weeks × 3 working days = **24 working days** = **4 sprints × 6 days** |
| Plan date | 8 October 2026 |
| Source of truth | BRD v1.0, SRS v1.0, System Architecture, Database Requirements Specification, API Specification v1.0 (all dated 7 Oct 2026, Draft) |
| Status labels | **[Confirmed]** = stated in the source docs · **[Assumption]** = decision made in this plan so work can proceed · **[TBD]** = unresolved in the docs, not silently decided |

> **How to read this plan.** Endpoint IDs (`E001`–`E205`) come from API Specification §33. Requirement IDs (`SRS-FR-xxx`, `SRS-ACC-xxx`, `BRU-xx`, `BRP-xx`, …) are copied from the documents; no IDs were invented. Anything not defined by the documents is labelled **[Assumption]** and registered in §7.4.

---

## 1. Project Overview

FINORA is an integrated financial ERP for financial-service companies. The documented business lifecycle (BRU-12) is:

```text
Lead → Opportunity → Client → Contract → Service → Assignment → Task
     → Document / Timesheet → Invoice → Payment → Journal Entry → Ledger
     → Reports → Dashboard → AI Analysis
```

Two principles drive every planning decision:

1. **Accounting is the single trusted source of financial truth** (BRU-04, SRS-ACC-001). Reports, dashboards and AI all read from posted accounting data.
2. **AI is read-only and advisory** (BRU-08/09/10, SRS-AI-009). It never calculates trusted figures and never writes.

**Goal of this phase:** deliver a backend that is complete and stable enough for frontend integration: 205 HTTP endpoints plus the `/hubs/notifications` SignalR hub, prioritised by MoSCoW and dependency, with testing running continuously rather than at the end.

## 2. Scope & Constraints

### 2.1 In scope
- ASP.NET Core Web API, Clean Architecture modular monolith, SQL Server, EF Core, ASP.NET Identity + JWT, MediatR/CQRS pipeline, SignalR, background processing, outbox/events, audit, AI orchestration.
- Backend testing and QA: unit, integration, API, security, financial, regression, E2E.
- API documentation (OpenAPI), Postman collection, backend README/runbook.

### 2.2 Explicitly out of scope
- Frontend / UI / UX / React / frontend integration or testing.
- Internal chat (SRS-FR-085, SRS-RT-014: *Won't Have this release*).
- Anything the docs mark **TBD** with no decision (see §7.4); these get a clearly labelled default or are deferred, never silently promoted to requirements.

### 2.3 Constraints
| Constraint | Value |
| --- | --- |
| Working days | 3 per week, 24 total |
| Team | Backend + QA only. The docs do not give headcount, so roles are used: **Technical Lead (TL)**, **Backend Dev 1 (BE1)**, **Backend Dev 2 (BE2)**, **QA Engineer 1 (QA1, automation/API)**, **QA Engineer 2 (QA2, manual/security/financial)**. **[Assumption]** The TL also codes ~50% of the time. |
| Feature freeze | End of Day 21 (Sprint 4, Day 3). Days 22–24 contain **no new features**. |

## 3. Source Documents

| # | Document | Used for |
| - | --- | --- |
| 1 | Business Requirements Document (BRD): `BR-FR-xxx`, `BRU-01…12`, `BRP-01…11`, `OQ-xx` | Business rules, priorities (MoSCoW), notification catalog |
| 2 | Software Requirements Specification (SRS): `SRS-FR-001…085`, `SRS-AUTH/AUTHZ/ORG/CRM/OPS/DOC/INV/PAY/EXP/ACC/JE/INT/RT/AUD/AI/BG/ERR/API/CQRS/NFR`, `SRS-TBD-01…18` | Functional and non-functional requirements, test traceability |
| 3 | System Architecture Document | Layers, pipeline behaviours, idempotency, concurrency, transactions, outbox, SignalR, background, AI |
| 4 | Database Requirements Specification | Entity list, relationships, constraints, implementation order |
| 5 | API Specification (205 endpoints + 1 hub) | Endpoint coverage, permissions, MoSCoW grouping, API TBD list (39 items) |
| 6 | README | Documentation flow |

## 4. Timeline

| Week | Working days | Sprint | Theme |
| --- | --- | --- | --- |
| 1 | D1–D3 | Sprint 1 | Foundation, Identity, Authorization |
| 2 | D4–D6 | Sprint 1 | Organization, Services catalog, Audit infra, hardening |
| 3 | D7–D9 | Sprint 2 | CRM → Clients → Contracts |
| 4 | D10–D12 | Sprint 2 | Assignments, Tasks, Documents, Timesheets, hardening |
| 5 | D13–D15 | Sprint 3 | Accounting core, Invoices |
| 6 | D16–D18 | Sprint 3 | Payments, Expenses, reconciliation, financial hardening |
| 7 | D19–D21 | Sprint 4 | Notifications/SignalR, Reports, Dashboards, Jobs, AI → **feature freeze** |
| 8 | D22–D24 | Sprint 4 | Full regression, E2E, security, financial reconciliation, release |

**Weekly rhythm (3 days)**

| Day of week | Focus |
| --- | --- |
| Day A | Planning (Sprint Planning only on the first day of a sprint; otherwise 15-min sync) + design + implementation |
| Day B | Implementation + integration + code review |
| Day C | QA verification + bug fixing + refinement + 15-min weekly demo. Sprint Review + Retrospective on the sprint's last day (D6, D12, D18, D24) |

**Rule: no feature is "done" on the day it is coded.** QA verifies it on the next working day at the latest. Each day below therefore shows both the new work and the verification of the previous day's work.

## 5. Architecture & Technical Baseline

### 5.1 Solution structure [Confirmed: Architecture §5]
```text
FINORA.sln
├── src
│   ├── FINORA.API             (controllers/V1, hubs, middleware, composition root)
│   ├── FINORA.Application     (commands/queries, handlers, validators, behaviors, DTOs, ports)
│   ├── FINORA.Domain          (aggregates, value objects, events, invariants; no dependencies)
│   └── FINORA.Infrastructure  (EF Core, Identity, JWT, outbox, idempotency, audit, storage, AI adapter, SignalR sender, workers)
└── tests
    ├── FINORA.UnitTests
    ├── FINORA.IntegrationTests
    └── FINORA.ArchitectureTests
```

### 5.2 Command pipeline [Confirmed: Architecture §8.2]
`Logging/Correlation → Authorization (permission + data scope) → Validation (FluentValidation) → Idempotency (financial commands) → Transaction (state + audit + outbox + idempotency record, one commit) → Handler → post-commit events`. Queries use auth + scope + validation + handler only.

### 5.3 Cross-cutting mechanisms to build once and reuse
| Mechanism | Source | Built in |
| --- | --- | --- |
| Uniform error envelope (400/401/403/404/409/422/500/502/503), validation errors listed together | SRS-ERR-001/002, API §6–7 | S1 D1 |
| Success/collection envelope, pagination (default 20 / max 100 **[Recommendation]**), whitelisted filter/sort | SRS-API-004/005 | S1 D1/D4 |
| JWT + rotating single-use refresh token, reuse detection | SRS-AUTH-002/004 | S1 D2 |
| Permission evaluation from server store + data-scope resolver | SRS-AUTHZ-002/003/007 | S1 D3–D4 |
| Optimistic concurrency (`rowversion` → opaque `version`, stale → 409) | SRS-API-010, Arch §14 | S1 D4 (convention) → applied per module |
| Audit in same transaction, append-only | SRS-AUD-004/005 | S1 D5 |
| Outbox + post-commit dispatcher | Arch §15–16 | S1 D5 (collection) → S4 D1 (handlers) |
| Idempotency store (`Idempotency-Key`, hash mismatch → 409, replay header) | SRS-API-009, Arch §13 | S3 D1 |
| `Money` value object, `IRoundingPolicy`, `decimal(19,4)` **[Recommendation]** | SRS-INT-008, SRS-INV-004 | S1 D1 (type) → S3 (policy) |
| UTC `IClock` | SRS-NFR-015 | S1 D1 |

### 5.4 Test and quality tooling (only what the stack needs)
| Need | Tool |
| --- | --- |
| Unit tests | xUnit, FluentAssertions, NSubstitute |
| Test data | Bogus (or hand-written builders for financial data) |
| API/integration tests | `WebApplicationFactory<Program>` against a real SQL Server (Testcontainers; LocalDB as fallback) |
| DB reset between tests | Respawn |
| Architecture rules | NetArchTest (the architecture doc requires architecture tests: SRS-NFR-007) |
| Coverage | coverlet + ReportGenerator |
| Manual/exploratory API testing | Postman collection generated from `/openapi/v1.json` (E205) |
| CI | GitHub Actions (or equivalent): build, test, coverage on every PR |
| Optional (only if time allows) | k6 for 3 performance-sanity scenarios; FsCheck for property tests on journal balance and invoice totals |

No other tools are introduced.

---

## 6. Module Inventory

Modules follow Architecture §4 exactly (21 modules), mapped to API sections and DB domains.

| # | Module | API section | Endpoints | DB domain | Sprint |
| -: | --- | --- | -: | --- | --- |
| 1 | Authentication & Identity | §11 | 5 (E001–E005) | Identity & Security | S1 |
| 2 | Authorization (users, roles, permissions) | §12 | 15 (E006–E020) | Identity & Security | S1 |
| 3 | Organization (departments, employees) | §13 | 13 (E021–E033) | Organization | S1 |
| 4 | Services (catalog) | §15.1 | 6 (E061–E066) | Contracts & Services | S1 (pulled forward: dependency of Contracts) |
| 5 | Audit | §27 | 2 (E189–E190) | Audit | S1 (infra + review) |
| 6 | Health & System | §30 | 4 (E202–E205) | n/a | S1 |
| 7 | CRM (leads, opportunities, activities) + Clients | §14 | 27 (E034–E060) | CRM | S2 |
| 8 | Contracts & Contracted services | §15.2–15.3 | 16 (E067–E082) | Contracts & Services | S2 |
| 9 | Assignments, Tasks, Workload | §16 | 18 (E083–E100) | Operations | S2 |
| 10 | Documents | §17 | 8 (E101–E108) | Documents | S2 |
| 11 | Timesheets | §18 | 7 (E109–E115) | Timesheets | S2 |
| 12 | Accounting (CoA, journal, ledger, balances, trial balance, reconciliation) | §22 | 24 (E146–E169) | Accounting | S3 |
| 13 | Invoicing | §19 | 14 (E116–E129) | Billing | S3 |
| 14 | Payments | §20 | 5 (E130–E134) | Payments | S3 |
| 15 | Expenses | §21 | 11 (E135–E145) | Expenses | S3 |
| 16 | Reporting | §23 | 10 (E170–E179) | Reporting (`ReportRun` conditional) | S4 |
| 17 | Dashboards | §24 | 4 (E180–E183) | derived | S4 |
| 18 | Notifications + SignalR | §25–26 | 5 (E184–E188) + 1 hub | Notifications | S4 |
| 19 | Background Processing | §28 | 4 (E191–E194) | BackgroundJob | S4 |
| 20 | AI | §29 | 7 (E195–E201) | AIRequest, AIResult, AnomalyFlag | S4 |
| 21 | Events / Outbox (internal) | n/a | 0 | OutboxMessage | S1 → S4 |
| | **Total** | | **205 + 1 hub** | | |

**Why Accounting is built before Invoices.** Invoice *issue* and payment recording must create the journal entry **inside the same transaction** (SRS-PAY-004, SRS-INT-001, Arch §16.2 note). The posting engine must therefore exist first. This also matches the DB implementation order in the prompt: Expenses → Accounting, Billing → Payments.

---

## 7. Implementation Strategy

### 7.1 Vertical slices on shared infrastructure
Sprint 1 builds the pipeline and endpoint templates once. From Sprint 2, each feature is a slice: domain rules → command/query + validator → handler → controller → migration → tests. A slice is not accepted without its tests (see §27).

### 7.2 Endpoint prioritisation (MoSCoW, from SRS priorities and API §33)

| Class | Count | Meaning | Endpoints |
| --- | -: | --- | --- |
| **Must Have** | 140 | Required by a Must SRS-FR or a hard dependency of one | Everything not listed below |
| **Should Have** | 55 | SRS "Should" or API-spec Recommendation | E005, E015, E017, E033, E049, E057–E066, E076, E082, E098–E099, E104, E106–E113, E120, E126–E127, E132, E134, E137–E139, E144–E145, E169, E175, E178, E182–E188, E191–E194, E196–E198 |
| **Could Have** | 4 | SRS "Could" or TBD workflow | E100 (performance), E114–E115 (timesheet review, workflow TBD), E179 (async report generate, thresholds TBD) |
| **Future / TBD** | 2 | No decided contract or policy | E041 (lead reopen), E174 (Accounts Payable: OQ-15, "no contract defined" per API §35) |
| **Technical** | 4 | Infrastructure | E202–E205 |
| **Total** | **205** | | |

**Dependency overrides (a "Should" built early because a "Must" needs it):**
- **Service catalog E061–E066** is Should (SRS-FR-023) but Contracts need services (SRS-FR-021, Must) → built in Sprint 1.
- **Background jobs E191–E194** are Should (SRS-FR-083) but AI analysis (SRS-FR-071, Must) is asynchronous (API §29) → built before AI in Sprint 4.
- **Notification persistence E184–E188** is Should (SRS-FR-078) but SignalR delivery (SRS-FR-077, Must) persists first (SRS-RT-006) → built together.

**Handling of Future/TBD:** E041 and E174 are **not built**. They are listed in the release notes as deferred. E114–E115, E179 and E127 are built only after all Must/Should items of their sprint pass the gate, using the labelled assumption (A-11, A-14, A-07).

### 7.3 Ordering rules
1. Hard dependencies are never inverted (see §24).
2. Money-moving code (Sprint 3) gets the strictest process: two-person review, financial test suite green before merge, no merging on Day C without QA sign-off.
3. Each sprint ends with a **quality gate** (§28). A sprint is not closed with an open Sev-1/Sev-2 bug.
4. Scope-cut ladder (if the team falls behind, cut in this order; never cut tests): ① Could items → ② Should items without dependants → ③ Should items with simple workarounds. **Must items are never cut.**

### 7.4 TBD & Assumption Register
Defaults let work proceed. Every default is **config-driven or isolated behind an interface**, so changing it costs hours, not days. "Decide by" is the last working day on which a decision can be absorbed without rework.

| ID | TBD source | Plan default **[Assumption]** | Isolated behind | Decide by |
| --- | --- | --- | --- | --- |
| A-01 | Headcount (not in docs) | TL + 2 BE + 2 QA | n/a | before D1 |
| A-02 | Permission catalog / role matrix (SRS-TBD-03, API §34 #2) | Use API §33 permission names. Seed roles from BRD-defined cells; **cells marked (TBD) default to deny** (least privilege). | Permission seed file | D3 |
| A-03 | Data scope per role (SRS-TBD-04, #3) | Employee = own; Manager = own team/assignments; others = company-wide only where BRD-defined | `IDataScopeResolver` | D6 |
| A-04 | Multi-role per user; Admin visibility (OQ-14, #4) | Multi-role supported by schema (UserRole table is N:M); Admin has no business-data access beyond what API §33 lists | Seed | D3 |
| A-05 | Token lifetimes (SRS-TBD-01, #5) | Access 15 min; refresh 7 days; rotating single-use | `appsettings` | D2 |
| A-06 | Password policy / reset (SRS-TBD-02, #6) | Identity defaults + min length 8 + lockout 5 attempts / 15 min. **Password reset NOT built.** | Identity options | D2 |
| A-07 | Concurrency mechanism (SRS-TBD-11, #8) | `rowversion` mapped as concurrency token, exposed as opaque `version` in DTOs | EF config | D4 |
| A-08 | Idempotency retention (#9) | 7 days, purged by scheduled job | `IdempotencyOptions` | S3 D1 |
| A-09 | File storage (SRS-TBD-05, #10) | `IFileStorage` + local-disk adapter; allowed types/size in config (e.g., pdf, docx, xlsx, png, jpg; 10 MB). No versioning, no malware scan. | `IFileStorage` | S2 D5 |
| A-10 | Rate limits/CORS (SRS-NFR-002, #11) | Built-in ASP.NET rate limiter on `/auth/*`; CORS origins from config | Config | D2 |
| A-11 | Timesheet workflow (OQ-03, #36) | Draft → Submitted → Approved/Rejected; no max-hours rule; timesheets not required for billing (BRP-09 only for time-based services) | Domain state machine | S2 D5 |
| A-12 | Currency/tax/rounding (SRS-TBD-17, #31) | Single currency (code in config); `decimal(19,4)`; rounding `MidpointRounding.AwayFromZero` at line level via `IRoundingPolicy`; tax and discount are invoice-level amounts (API §19 Recommendation) | `IRoundingPolicy`, `Money` | S3 D3 |
| A-13 | Accounting recognition points and account mapping (SRS-TBD-08, OQ-11, #28) | **Issue:** Dr Accounts Receivable / Cr Revenue (+ Cr Tax Payable if tax > 0). **Payment:** Dr Cash/Bank / Cr Accounts Receivable. **Expense:** Dr Expense account (from category mapping) / Cr Cash/Bank. Seeded default Chart of Accounts. **Must be confirmed with the supervisor/domain advisor on S3 D1.** | `IAccountingPolicy` | **S3 D1** |
| A-14 | Posted-entry immutability and reversal (BRP-01, SRS-TBD-09, #29) | Posted entries are immutable; correction = reversal entry (counter-entry, status Reversed). Same pattern for payment reversal. | Domain rule | S3 D2 |
| A-15 | Overpayment policy (SRS-TBD-07, #27) | **Reject** payment > remaining balance (BRP-06, the SRS-recommended option) | Domain rule | S3 D4 |
| A-16 | Invoice credit/cancel with payments (SRS-FR-041, #32) | Cancel only if no non-reversed payments; "credit" (E127) = Should, built last in Sprint 3 as cancel + counter-entry; descoped first if behind | Domain rule | S3 D4 |
| A-17 | Billing trigger (OQ-12, #26) | **No auto-invoicing.** `AssignmentCompleted` only sets a billable-ready flag (Arch §4.1). Finance creates invoices manually. | Event handler | S2 D4 |
| A-18 | Fiscal periods (SRS-TBD-10, #30) | `FiscalPeriod` entity **not built** (conditional in DB spec); no period locking | n/a | **not in this phase** |
| A-19 | Invoice/entry/contract numbering (#33) | Sequence-based per type, e.g. `INV-000001`; gaps allowed (SRS-INV-010) | Number generator service | S3 D3 |
| A-20 | Approval workflows (SRS-TBD-15, #25) | Contracts: none (Draft → Active direct). Expenses: Recorded → Approved/Rejected (Should). Timesheets: per A-11. Invoices: none. | Domain state machines | S3 D5 |
| A-21 | Background framework (SRS-TBD-12, #21) | `BackgroundService` workers + SQL-backed `BackgroundJob` table behind `IBackgroundJobScheduler` (the architecture's recommended option) | Port | S4 D2 |
| A-22 | AI provider / model / data policy (SRS-TBD-06, #17) | `IAiProvider` port; **deterministic fake provider** for all automated tests; one real provider adapter chosen by the team on **S4 D1**; minimum-necessary context; AI facts block assembled by backend | `IAiProvider` | **S4 D1** |
| A-23 | AI validation failure (SRS-AI-004, #19) | **Reject** (job Failed with error summary) rather than flag | `AiOutputValidator` | S4 D3 |
| A-24 | AI result persistence (SRS-AI-010, #19) | Persist `AIRequest` (audit, minimal) and `AIResult` with expiry (7 days) | Retention config | S4 D3 |
| A-25 | Anomaly approach (OQ-08, #18) | Rule/statistical detector in backend; AI only explains; `AnomalyFlag` persisted (Open/Reviewed/Dismissed) | Detector interface | S4 D3 |
| A-26 | Forecast horizon (OQ-09) | Request parameter with allowed values 1, 3, 6 months; deterministic estimate labelled `isEstimate` | Config | S4 D3 |
| A-27 | Report export formats / async thresholds (#12, #13) | No export. Reports are synchronous; `reports/generate` (E179) is Could. | n/a | S4 D2 |
| A-28 | Aging buckets / cash-flow method (#15) | Buckets 0–30 / 31–60 / 61–90 / 90+ days; cash-flow = direct method from ledger cash accounts | Report config | S4 D1 |
| A-29 | Dashboard caching (#16) | No cache in this phase; compute from reports/KPI services | n/a | S4 D2 |
| A-30 | Real-time backplane (SRS-TBD-13, #22) | Single instance; no backplane | n/a | not needed |
| A-31 | Notification recipients (SRS-RT-005, #22) | Follow BRD notification tables (N-01…N-18); undefined ones: no push, event only | Recipient resolver | S4 D1 |
| A-32 | Notification preferences (SRS-FR-079, #23) | **Not built** (Could, OQ-04) | n/a | not in this phase |
| A-33 | Audit reviewer roles / retention (SRS-TBD-16, #24) | Admin and Finance can read (permission `Audit.Read`); retention not enforced | Permission seed | S1 D5 |
| A-34 | Localization / timezone (SRS-TBD-18, #37) | UTC everywhere; English messages | n/a | not in this phase |
| A-35 | Lead reopen, client duplicate rule, one open opportunity per lead (#34) | Reopen: not built (E041). Client duplicate = unique `registration identifier` when present, plus name+email warning. One open opportunity per lead. | Domain rule | S2 D1 |
| A-36 | Assignment creator, grouping, progress, deadline warnings (OQ-13, #35) | Creator: Management (permission `Assignments.Create`). One assignment per contracted service (SRS-OPS-001 as written). Progress = completed tasks ÷ non-cancelled tasks. Deadline warning = 2 days before. | Domain services | S2 D3 |
| A-37 | Department hierarchy / reporting line (#38) | `parent department` and `manager employee` fields supported; no depth limit but cycle check | Domain rule | S1 D4 |
| A-38 | OpenAPI exposure (SRS-API-013, #39) | Served at `/openapi/v1.json`, authenticated in non-development environments | Config | S1 D5 |

> **Action for the team before Day 1:** review A-02, A-13, A-15, A-16 and A-22 with the supervisor. They are the five assumptions with the highest rework cost if wrong.

---

## 8. Sprint Overview

| Sprint | Weeks | Main Focus | Backend | Testing | Deliverable |
| --- | --- | --- | --- | --- | --- |
| **1** | 1–2 (D1–D6) | Foundation & Security | Solution, pipeline, Identity/JWT, RBAC, Organization, Service catalog, audit + outbox infra, health, OpenAPI | Test infra, architecture tests, authz matrix harness, token security tests | **45 endpoints**; secure, audited foundation; CI green |
| **2** | 3–4 (D7–D12) | CRM, Contracts & Operations | Leads → Opportunities → Clients, Contracts, Contracted services, Assignments, Tasks, Documents, Timesheets | Workflow/state-machine tests, scope tests, E2E slice Lead → Task | **76 endpoints**; Lead → Task workflow stable |
| **3** | 5–6 (D13–D18) | Billing, Expenses & Accounting | CoA, journal engine, posting/reversal, ledger, trial balance, invoices, payments, expenses, reconciliation, idempotency, concurrency | Financial test suite, concurrency/idempotency tests, E2E Invoice → Payment → Ledger | **54 endpoints**; financially consistent core |
| **4** | 7–8 (D19–D24) | Reporting, AI, Real-Time, Jobs & Stabilization | Outbox handlers, notifications, SignalR, reports, KPIs, dashboards, jobs, AI; then **no new features** | Full regression, E2E, security, financial reconciliation, performance sanity | **30 endpoints + hub**; release-ready backend |

**Endpoint distribution (sums to 205):** S1 = 45 · S2 = 76 · S3 = 54 · S4 = 30.

| Sprint | Must | Should | Could | Future/TBD | Technical |
| --- | -: | -: | -: | -: | -: |
| 1 | 31 | 10 | 0 | 0 | 4 |
| 2 | 54 | 18 | 3 | 1 | 0 |
| 3 | 43 | 11 | 0 | 0 | 0 |
| 4 | 12 | 16 | 1 | 1 | 0 |

**Why Sprint 4 is not simply "the rest".** Sprint 4 carries the fewest endpoints but the hardest integration (events, real-time, async jobs, AI). The feature freeze on D21 deliberately leaves D22–D24 for stabilization, as required.

**Deviation from the suggested sprint structure (validated against the docs):**
1. **Service catalog moved to Sprint 1** because Contracts depend on it (SRS-FR-021).
2. **Audit review endpoints and health/OpenAPI moved to Sprint 1** to lighten Sprint 4 and get audit proven early (SRS-AUD-004 applies to every later financial operation).
3. **Documents and Timesheets placed in Sprint 2** (they attach to Tasks, SRS-OPS-009), not in Sprint 3.
4. **Accounting before Invoices inside Sprint 3**, as explained in §6.
5. **Outbox *collection* in Sprint 1, outbox *handlers* (notifications) in Sprint 4**, so events raised in S2/S3 are already persisted and testable.

---

## 9. Sprint 1 — Detailed Plan (Days 1–6, Weeks 1–2)

### Sprint Goal
A secure, audited, testable foundation: anyone can authenticate, every operation is authorized and scoped, the organization exists, and the pipeline (validation → transaction → audit → outbox) is proven before any business module depends on it.

### Sprint Objectives
1. Solution, layers, CI and test projects in place; architecture tests enforcing dependency rules from Day 1.
2. Full authentication (E001–E005) and authorization (E006–E020) with permission + data-scope evaluation.
3. Organization (E021–E033) and Service catalog (E061–E066).
4. Audit infrastructure, outbox collection, health and OpenAPI.

### Features and Requirements
| Area | Requirements | Endpoints |
| --- | --- | --- |
| Authentication | SRS-FR-002/003, SRS-AUTH-001…011 | E001–E005 |
| Authorization | SRS-FR-004/005/006/007/008, SRS-AUTHZ-001…010 | E006–E020 |
| Organization | SRS-FR-009/010/011, SRS-ORG-001…008 | E021–E033 |
| Services catalog | SRS-FR-023, SRS-CRM-007 | E061–E066 |
| Audit | SRS-FR-081/082, SRS-AUD-001…008 | E189–E190 |
| Technical | SRS-NFR-011/012, SRS-API-013 | E202–E205 |

### Modules
Authentication, Authorization, Organization, Services, Audit, Health, Events/Outbox (collection only).

### Dependencies
- Hard: SQL Server instance; repository + CI; assumptions A-02, A-05, A-06 agreed.
- External: none.

### Risks (sprint-specific)
| Risk | Mitigation |
| --- | --- |
| Permission matrix is TBD (SRS-TBD-03) and blocks authorization tests | A-02: seed from BRD-defined cells; (TBD) cells deny; data-driven authz tests make later changes cheap |
| Over-engineering the pipeline | Build only the behaviors listed in Architecture §8.2; no generic repository beyond `IUnitOfWork` + selective `IRepository<T>` |
| Team unfamiliar with Testcontainers/Respawn | QA1 + TL pair on D1; fallback is LocalDB |

### Agile ceremonies (lightweight)
Sprint Planning (D1, 60 min) · Technical design review of pipeline (D1, 30 min) · Requirements clarification of TBDs (D1, 30 min) · 15-min syncs (D2–D5) · Sprint Review (D6, 30 min) · Retrospective (D6, 30 min).

### Day 1 — Solution, pipeline skeleton, test infrastructure
**Backend**
- (TL) Create `FINORA.sln` with 4 src + 3 test projects; `Directory.Build.props`, analyzers, `.editorconfig`; GitHub Actions CI (build + test + coverage).
- (TL) Domain base: `Entity`, `AggregateRoot`, `IDomainEvent`, `Money`, `DomainException`. Application abstractions: `ICurrentUser`, `IClock`, `IUnitOfWork`, `Result<T>` (SRS-CQRS-005).
- (BE1) API shell: global exception middleware → uniform error envelope with `correlationId` (SRS-ERR-001/002); success/collection envelope; versioned routes `/api/v1` (SRS-API-008); Serilog structured logging, no secrets/PII (SRS-NFR-012).
- (BE2) Infrastructure: `FinoraDbContext`, SQL Server connection, UTC conventions, `decimal(19,4)` default for money, baseline migration.
**Database:** Baseline migration (empty domain + ASP.NET Identity schema placeholder). `CreatedAt/CreatedBy/UpdatedAt/UpdatedBy` convention via SaveChanges interceptor (DB-P-06).
**API:** None yet beyond skeleton `GET /health/live` (E203).
**Testing**
- (QA1) Test projects bootstrapped: `WebApplicationFactory`, Testcontainers SQL Server, Respawn, base `ApiTestBase`. Smoke test boots the API.
- (QA2) Test plan v1: test case template, bug template (§26), environments.
- (TL) First **architecture tests**: Domain has no references to EF/ASP.NET/MediatR; Application has no EF/ASP.NET; API has no EF/Domain reference in controllers (SRS-NFR-007, Arch §5.5).
**Deliverable:** Solution builds in CI; smoke test + architecture tests green; error envelope returns correct shape.

### Day 2 — Authentication
**Backend**
- (BE1) ASP.NET Identity (`ApplicationUser` linked 0..1 to Employee later), roles table; JWT issuing with identity + role claims (SRS-AUTH-010); `POST /auth/login` with generic failure message (SRS-AUTH-008), lockout (Locked status, SRS-AUTH-007).
- (BE1) `RefreshToken` entity (hash only, never raw), rotation single-use, reuse of a revoked token revokes the chain (SRS-AUTH-004); `POST /auth/refresh`, `/auth/logout` (SRS-AUTH-005), `GET /auth/me`, `POST /auth/change-password`.
- (BE2) Pipeline behaviors: `LoggingBehavior`, `ValidationBehavior` (FluentValidation, all errors together), `AuthorizationBehavior` with `IRequiresPermission` marker, `TransactionBehavior` (READ_COMMITTED_SNAPSHOT).
- (BE2) Auth rate limiting on `/auth/*` (A-10); security-event logging hook (audit comes D5).
**Database:** Identity tables, `RefreshToken` (token hash unique, expires-at, revoked-at, replaced-by), user status (Active/Inactive/Locked).
**API:** E001, E002, E003, E004, E005.
**Testing**
- Unit: token service (claims, expiry), refresh rotation logic, lockout policy, validators.
- Integration: login → me → refresh → logout round trip; reuse of old refresh token → 401 and chain revoked; wrong password → generic error; lockout after N failures.
- API: 200/400/401 per endpoint.
- Target coverage on Identity application code: ≥ 85%.
**Deliverable:** A user can sign in, refresh, sign out; tokens rotate safely.

### Day 3 — Authorization: users, roles, permissions
**Backend**
- (BE1) `Permission`, `Role`, `UserRole`, `RolePermission` entities; permission catalog seed using API §33 names (`Users.Create`, `Invoices.Issue`, …); 7 system roles seeded (Admin, CEO/Management, Finance, HR, Sales, Manager, Employee), system roles not deletable; default role→permission seed per A-02.
- (BE1) `IPermissionEvaluator` reading the authoritative store (so permission changes apply without waiting for token expiry, SRS-AUTH-010) with short-lived cache + invalidation on `PermissionChanged` (Arch §11.6).
- (BE2) Users: create (links to employee when Org exists; stub link for now), list/get, deactivate/activate (sessions invalidated, **cannot remove last Admin**, SRS-FR-004), assign/remove role (SRS-FR-005). Roles list/get/create/update; permission catalog; replace role permissions (SRS-FR-006).
- (BE2) `PermissionChanged` domain event raised; refresh tokens revoked on role change/deactivation (SRS-AUTH-005).
**Database:** Role/Permission/UserRole/RolePermission with unique constraints `(User,Role)`, `(Role,Permission)`; permission seed migration.
**API:** E006–E020 (15 endpoints).
**Testing**
- (QA1) **Authorization matrix harness**: data-driven test `endpoint × role → expected 200/403` generated from the permission seed; reused every sprint.
- Unit: last-admin protection, role-permission replacement, evaluator cache invalidation.
- Integration: deactivate user → existing refresh token fails; role change takes effect on next request.
- Security: tampered JWT, expired JWT, missing token → 401; wrong role → 403.
**Deliverable:** RBAC works end to end; authz matrix harness runs in CI.

### Day 4 — Organization + conventions
**Backend**
- (BE2) `Department` (unique name, active flag, optional parent with cycle check, A-37) and `Employee` (unique code and work email, department required, status Active/Inactive, optional manager, link to user 0..1). Deactivation rules: inactive employee cannot receive tasks; warning/flag if open tasks exist (SRS-FR-011, SRS-ORG-006; `open-tasks` returns empty until S2).
- (BE1) `IDataScopeResolver` skeleton (Self / Team / Company scopes from `ICurrentUser`, A-03); query helpers for pagination (default 20/max 100), whitelisted filter/sort/search (SRS-API-004/005), `version` (rowversion) convention applied to base entity (A-07); out-of-scope resource → 404 (SRS-AUTHZ-008).
- (TL) Code review of D2–D3; refine pipeline ordering; document module template (folder layout, naming, how to add an endpoint).
**Database:** `Departments`, `Employees` (+ unique indexes), `User.EmployeeId` unique FK; rowversion on Employee/Department.
**API:** E021–E033 (13 endpoints). E033 returns an empty list until S2.
**Testing**
- Unit: employee state rules, department cycle detection.
- Integration: unique code/email conflicts → 409; inactive department blocks new employee; create user ↔ employee link.
- API: validation failures (missing fields), 401/403 for non-HR, 404, 409.
- Authz: matrix harness extended to Organization.
**Deliverable:** Organization module complete; module template documented.

### Day 5 — Audit, outbox, Service catalog, technical endpoints
**Backend**
- (BE1) `AuditLog` (single table: timestamp, user/system, action, entity type/id, outcome, old/new values, financial reference, correlation id, client info); `AuditBehavior` writes **inside the transaction**, failure to audit fails the operation (SRS-AUD-004); **append-only** enforced (EF interceptor rejects update/delete; DB-level permission documented) (SRS-AUD-005); passwords/tokens never logged (SRS-AUD-007). Retro-fit audit onto Auth/Users/Roles/Permissions/Employees (security events: SRS-AUTH-009).
- (BE1) `GET /audit-logs` + `/{id}` with filters by user, entity, action, date range, financial reference (SRS-AUD-006).
- (BE2) `Service` catalog: unique code, category (Accounting/Consulting/Tax/Audit), active flag; CRUD + activate/deactivate.
- (TL) `OutboxMessage` table; aggregates raise domain events collected by `UnitOfWork` and persisted in the same transaction (dispatcher comes S4 D1). Health: `/health`, `/health/live`, `/health/ready` (SQL check); OpenAPI generated at `/openapi/v1.json` (A-38).
**Database:** `AuditLogs`, `OutboxMessages`, `Services` (unique code).
**API:** E189–E190, E061–E066, E202–E205.
**Testing**
- Unit: audit entry builder (who/what/when/entity/old/new), event collection.
- Integration: failed audit write rolls back the business change; attempt to update an audit row is rejected; audit rows exist for login, role change, employee create.
- Security: audit content contains no secrets.
- API: services CRUD + permission tests; health endpoints anonymous and minimal.
**Deliverable:** Every write in S1 is audited; outbox rows are written; OpenAPI available.

### Day 6 — Hardening, regression, Sprint 1 close
**Backend:** Fix defects; refactor duplicated code into the module template; XML docs/OpenAPI annotations for E001–E033; final review of pipeline; seed script for demo data (users per role).
**Database:** Review indexes against DB §12 for S1 tables; verify migrations apply on a clean DB and upgrade path works.
**API:** Postman collection v1 generated from OpenAPI; environment variables for tokens.
**Testing**
- Full S1 regression (automated) + exploratory session by QA2.
- Security pass: token tampering, refresh reuse, brute-force/lockout, 401 vs 403 vs 404 correctness, CORS/security headers present.
- Bug verification and triage; coverage report.
**Ceremonies:** Sprint Review (demo: login → create role → create employee → create user → audit trail) and Retrospective.
**Deliverable:** Sprint 1 gate passed (§28).

### Sprint 1 Testing Summary
| Type | Scope | Automated |
| --- | --- | --- |
| Unit | Token/refresh logic, validators, last-admin rule, department/employee rules, audit builder | Yes |
| Integration | Login/refresh/logout, role change effect, transaction + audit atomicity | Yes |
| API | E001–E033, E061–E066, E189–E190, E202–E205 (all groups: happy, 400, 401, 403, 404, 409) | Yes (core), Postman (exploratory) |
| Security | JWT tampering/expiry, refresh reuse, lockout, role/permission restriction | Yes + manual |
| Architecture | Layer dependency rules, no EF in API | Yes |

### Sprint 1 Deliverables
45 endpoints implemented and tested · CI pipeline · architecture tests · authz harness · audit + outbox infra · Postman collection v1 · module template doc · seed data.

### Sprint 1 Definition of Done
Project-wide DoD (§27) applies. Sprint-specific additions: every endpoint has permission attribute, validator, audit (for writes), OpenAPI annotation, and a row in the authz matrix harness.

### Sprint 1 Exit Criteria
See **Gate 1** in §28.

---

## 10. Sprint 2 — Detailed Plan (Days 7–12, Weeks 3–4)

### Sprint Goal
The business lifecycle runs from **Lead to Task** with documents and timesheets attached: Lead → Opportunity → Client → Contract → Contracted Service → Assignment → Task → Document/Timesheet, with every status transition validated server-side, scoped, audited and tested.

### Sprint Objectives
1. CRM and Clients (E034–E060); Contracts and Contracted services (E067–E082).
2. Assignments, Tasks, progress, workload (E083–E100).
3. Documents (E101–E108) and Timesheets (E109–E115).
4. Domain events raised for all business transitions (stored in outbox; handlers in S4).

### Features and Requirements
| Area | Requirements | Endpoints |
| --- | --- | --- |
| Leads | SRS-FR-012/013, SRS-CRM-001/004 | E034–E041 (E041 deferred) |
| Opportunities & conversion | SRS-FR-014/015/016, SRS-CRM-002, BRP-02 | E042–E050 |
| Clients | SRS-FR-017/019, SRS-CRM-005, BRP-05 | E051–E057 |
| CRM activities | SRS-FR-018 | E058–E060 |
| Contracts | SRS-FR-020/021/022/024, SRS-CRM-003/006 | E067–E082 |
| Assignments | SRS-FR-025/026/031/032, SRS-OPS-001/002/010/011, BRP-03 | E083–E091 |
| Tasks | SRS-FR-027/028/029/030, SRS-OPS-003…008, BRP-04 | E092–E100 |
| Documents | SRS-FR-033/034, SRS-DOC-001…007 | E101–E108 |
| Timesheets | SRS-FR-035/036, BRP-09 | E109–E115 |

### Dependencies
- Hard: Sprint 1 gate (Identity, Organization, Services, audit, outbox).
- Soft: Documents' parent-entity authorization reuses Task/Assignment/Contract/Client scope rules.
- Assumptions to confirm on D7: A-35 (duplicate client rule), A-36 (assignment/progress rules), A-09 (file storage), A-11 (timesheet workflow), A-17 (no auto-invoicing).

### Risks
| Risk | Mitigation |
| --- | --- |
| 76 endpoints in 6 days | Endpoint template from S1; state machines share one `StateTransition` helper; Could items (E100, E114–E115) last; scope-cut ladder (§7.3) |
| Contracted-service entity needed by two developers on D9 | Agree entity skeleton on D8 end-of-day; BE2 merges it first thing D9 |
| Parent-entity authorization for documents is complex | Single `IParentAuthorizationResolver`; tests per parent type |
| Task scope rules unclear (SRS-TBD-04) | A-03 defaults; tests parameterised so the scope table can change |

### Day 7 — CRM: Leads, Clients, Service links
**Backend**
- (BE1) `Lead` aggregate: New → Contacted → Qualified/Disqualified; reason required when disqualified; invalid transitions rejected; owner (Sales user); duplicate detection warning; `LeadQualified` event (SRS-FR-012/013).
- (BE1) `CrmActivity` (type, note, date, user, parent reference): record + history for lead/opportunity/client (SRS-FR-018, Should).
- (BE2) `Client` aggregate: Active/Inactive, unique registration identifier when present (A-35), contact details required; **no delete when contracts/invoices exist → 409** (SRS-FR-019, BRP-05); `ClientCreated` event. Client delete (E057) only for clients without history.
**Database:** `Leads`, `CrmActivities`, `Clients` (+ unique indexes, owner FKs, rowversion on Client/Lead).
**API:** E034–E040, E058–E060, E051–E057.
**Testing**
- Unit: lead state machine (valid/invalid), disqualify-reason rule, client delete protection rule.
- Integration: lead lifecycle; duplicate handling; scope: Sales sees own leads.
- API: 400 (missing contact), 403 (Employee), 404, 409 (invalid transition, duplicate).
- Authz harness extended.
**Deliverable:** Lead and Client modules working; activity history recorded.

### Day 8 — Opportunities, conversion, Contracts
**Backend**
- (BE1) `Opportunity`: created **only from a Qualified lead** (BRP-02), expected value ≥ 0, service interest, stages Open → Proposal → Negotiation → Won/Lost; Won requires value + service interest; Lost requires reason; one open opportunity per lead (A-35).
- (BE1) Conversion: `GET /opportunities/{id}/client-matches` (reuse existing client instead of duplicating), `POST …/convert-to-client` — one-way, not already converted, origin link stored; `OpportunityConverted` event (SRS-FR-016).
- (BE2) `Contract` aggregate: Draft → Active → Suspended → Completed/Terminated; start ≤ end, value ≥ 0, client Active, owner required; terminate requires reason; contract number generator (A-19); **rowversion required** (SRS-API-010); change history view (SRS-FR-024, E076); `ContractCreated`/`ContractStatusChanged` events.
**Database:** `Opportunities` (lead FK, client FK), `Contracts` (+ unique number, version), contract history via audit.
**API:** E042–E050, E067–E076.
**Testing**
- Unit: opportunity stage rules, conversion rule (Won only, once), contract transition table (all valid/invalid pairs), date/value validation.
- Integration: Lead → Qualify → Opportunity → Won → Convert → Client; convert twice → 409; contract concurrent update → 409 (stale version).
- API: full negative matrix for conversion and contract status actions.
**Deliverable:** Lead → Opportunity → Client conversion and Draft contracts working.

### Day 9 — Contracted services, Assignments
**Backend**
- (BE2) `ContractService` (contract, service, agreed price, billing basis [TBD OQ-12 → nullable], status Pending/InProgress/Completed/Cancelled): add/update/remove only in Draft; cancel allowed after activation (SRS-FR-021); contract needs ≥ 1 service to activate (SRS-CRM-003).
- (BE1) `Assignment` aggregate: created **only from a service on an Active contract** (BRP-03, SRS-OPS-011: not for Suspended/Terminated); one accountable manager (Active employee with manager role); statuses Created/InProgress/OnHold/Completed/Cancelled; assign/reassign manager; hold/resume/cancel; `AssignmentCreated` event (SRS-FR-025/026).
- (TL) Contract status handler reaction: suspension/termination blocks new assignments (Arch §16.2: `ContractStatusChanged`).
**Database:** `ContractServices` (unique `(Contract, Service)`), `Assignments` (rowversion).
**API:** E077–E082, E083–E090.
**Testing**
- Unit: assignment state machine, "Active contract only" rule, manager eligibility rule.
- Integration: cannot create assignment on Draft/Suspended contract; reassign manager audited.
- Authz: Manager (own) vs Management on hold/cancel/complete.
**Deliverable:** Contract → Contracted service → Assignment.

### Day 10 — Tasks, progress, workload
**Backend**
- (BE1) `Task` aggregate: title, priority, deadline (≥ today; within assignment period is TBD → not enforced), single assignee (BRP-04), statuses To Do → In Progress → (Blocked) → Completed/Cancelled; only assignee or manager may change status (SRS-OPS-008); inactive employee cannot be assignee (SRS-FR-011); **rowversion required**; `TaskAssigned`, `TaskStatusChanged`, `TaskCompleted` events; `TaskStatusHistory` (append-only).
- (BE2) Progress calculation domain service (A-36) → `GET /assignments/{id}/progress`; `Complete assignment` (all tasks Completed/Cancelled, ≥ 1 Completed) raising `AssignmentCompleted` → billable-ready flag (A-17); workload query per employee (count/status of open tasks, scoped to team); `employees/{id}/open-tasks` wired (E033); employee performance (E100, Could, last).
**Database:** `Tasks` (assignment FK, assignee FK, rowversion), `TaskStatusHistory`; billable-ready flag on Assignment.
**API:** E091, E092–E099, E090 (complete), E033 (wired), E100 (if time).
**Testing**
- Unit: task transitions, progress calculation (0 tasks, all cancelled, mixed), completion guard, scope rules.
- Integration: employee updates own task but not others' (403/404); manager updates any task in own assignment; concurrent status updates → one 409; progress changes after status change.
- API: employee list returns only own tasks.
**Deliverable:** Task lifecycle and assignment progress working.

### Day 11 — Documents and Timesheets
**Backend**
- (BE2) `Document` + `DocumentLink` (polymorphic reference: task, assignment, contract, client, expense): upload (multipart), metadata, content download, soft delete; `IFileStorage` with local-disk adapter (A-09); validation of content type/size from config (SRS-DOC-004); **access follows parent-entity authorization** (SRS-DOC-003) via `IParentAuthorizationResolver`; upload/delete/download audited (SRS-DOC-006); add/remove associations.
- (BE1) `Timesheet` entry: employee, task, work date (no future), hours > 0, Draft → Submitted → Approved/Rejected (A-11); employee edits own Draft only; manager reviews entries of own team (E114–E115 = Could).
**Database:** `Documents`, `DocumentLinks` (unique `(Document, target)`), `Timesheets` (hours > 0 check constraint, employee/task FKs).
**API:** E101–E108, E109–E113, then E114–E115.
**Testing**
- Unit: file validation rules, timesheet transitions, hours rule.
- Integration: user without access to the parent task cannot download (403/404); soft-deleted doc not downloadable; timesheet on a task not assigned to the user → 403.
- Security: path traversal in file name, wrong content type, oversize file.
**Deliverable:** Documents and Timesheets working.

### Day 12 — Integration, hardening, Sprint 2 close
**Backend:** Defect fixing; code review of all S2 handlers; verify audit coverage on every write (contract change, status transitions, document actions); verify every transition raises its event (outbox rows present); refactor duplicates.
**Database:** Index review vs DB §12 (lead/opportunity/contract/task lookups); migration upgrade test from S1 DB.
**API:** Postman collection v2; OpenAPI check for E034–E115.
**Testing**
- **E2E slice #1:** Lead → Opportunity → Client → Contract (Draft→Active) → Contracted service → Assignment → Task → Timesheet + Document → Task Completed → Assignment Completed.
- Regression of S1 (authz matrix, auth security tests).
- Data-scope tests per role (A-03); state-machine exhaustive tests; bug verification.
**Ceremonies:** Sprint Review (demo of the E2E slice) + Retrospective.
**Deliverable:** Sprint 2 gate passed (§28).

### Sprint 2 Testing Summary
| Type | Scope | Automated |
| --- | --- | --- |
| Unit | All state machines (lead, opportunity, contract, assignment, task, timesheet), conversion/eligibility rules, progress, file validation | Yes |
| Integration | Conversion chain, contract→assignment guards, event/outbox rows, parent-entity document authorization | Yes |
| API | E034–E115 (happy, 400, 401, 403, 404, 409) | Yes |
| Security | Scope tests (own vs team vs company), document access, upload abuse | Yes + manual |
| Concurrency | Contract and task stale-version → 409 | Yes |
| E2E | Lead → Task slice | Yes (1 scenario) |
| Regression | Sprint 1 suites | Yes |

### Sprint 2 Deliverables
76 endpoints in scope (75 built; E041 deferred) · full lifecycle Lead → Task · documents and timesheets · domain events in outbox · Postman collection v2 · E2E scenario #1.

### Sprint 2 Definition of Done / Exit Criteria
Project DoD (§27); exit criteria = **Gate 2** (§28).

---

## 11. Sprint 3 — Detailed Plan (Days 13–18, Weeks 5–6)

### Sprint Goal
A **financially correct** core: Accounting engine → Invoices → Payments → Expenses, where every financial operation is atomic, idempotent where required, concurrency-safe, audited and traceable to its source, and the trial balance always balances.

### Sprint Objectives
1. Accounting: chart of accounts, journal entries, posting, reversal, ledger, balances, trial balance, reconciliation (E146–E169).
2. Invoicing (E116–E129) and Payments (E130–E134) with backend-only calculations.
3. Expenses (E135–E145) with accounting entries.
4. Idempotency and concurrency proven on real commands; financial test suite established.

### Features and Requirements
| Area | Requirements | Endpoints |
| --- | --- | --- |
| Chart of accounts | SRS-FR-051, SRS-ACC-002 | E146–E151 |
| Journal entries | SRS-FR-052/053/054/055, SRS-ACC-003/004, SRS-JE-001…008, BRU-01, BRP-01 | E152–E164 |
| Ledger/Balances/Trial balance | SRS-FR-056/057/058/059, SRS-ACC-005/006/007/010, SRS-INT-004 | E165–E168 |
| Reconciliation | SRS-INT-003, Arch §12.5 (Recommendation) | E169 |
| Invoices | SRS-FR-037…041, SRS-INV-001…013, BRU-02, BRP-07/08 | E116–E129 |
| Payments | SRS-FR-042/043/045, SRS-PAY-001…009, BRU-03, BRP-06 | E130–E134 |
| Overdue detection | SRS-FR-044 | scheduled handler (no endpoint; scheduler arrives S4 D2) |
| Expenses | SRS-FR-046…050, SRS-EXP-001…006 | E135–E145 |
| Integrity | SRS-INT-001…008, BRU-04/05/06/11, SRS-API-009/010 | cross-cutting |

### Dependencies
- Hard: Sprint 2 gate (Clients, Contracts, ContractServices exist for invoice references).
- Hard: A-13 (accounting policy) confirmed on **D13**; A-15/A-16 on D16.
- Soft: Documents (receipt on expense) from S2.

### Risks
| Risk | Mitigation |
| --- | --- |
| Accounting policy undecided (SRS-TBD-08) | A-13 default behind `IAccountingPolicy`; decision meeting D13; tests assert behaviour through the policy so changes are localized |
| Concurrent payments produce wrong balance (SRS-PAY-009) | Invoice row carries the concurrency token; every payment command loads and updates it; stress test D18 |
| Rounding differences between line and total | Single `InvoiceCalculator` domain service; unit tests with edge decimals |
| Sprint is the highest-risk | Two-person review on all D13–D17 financial code; no merge without QA green on financial suite |

### Day 13 — Accounting foundation + idempotency/concurrency infrastructure
**Backend**
- (BE1) `Account` (unique code, type Asset/Liability/Equity/Revenue/Expense, parent without cycles, active flag; deactivate only if no open use; normal balance derived from type); seed default Chart of Accounts per A-13 (Cash/Bank, Accounts Receivable, Revenue, Tax Payable, Expense accounts).
- (BE1) `JournalEntry` + `JournalEntryLine` domain: ≥ 2 lines, each line debit **XOR** credit > 0, Σdebit = Σcredit (BRU-01), `Money` arithmetic only; draft can be saved unbalanced, **balance enforced at post** (API Recommendation); statuses Draft/Posted/Reversed; source type/id reference (SRS-ACC-009, SRS-INT-005).
- (BE2) **Idempotency infrastructure**: `IdempotencyRecord` (key, user, operation, request hash, status, response, expires), unique `(user, operation, key)`; `IdempotencyBehavior` (same key + same payload → stored response + `Idempotent-Replayed: true`; different payload → 409 `IDEMPOTENCY_KEY_REUSED`; in-progress → 409 + `Retry-After`; missing where required → 400); record committed in the same transaction as the effect (A-08).
- (BE2) `rowversion` + `DbUpdateConcurrencyException → 409 CONCURRENCY_CONFLICT` mapping verified on a test aggregate.
- (TL) **Decision meeting (30 min):** confirm A-13 accounting policy with supervisor; lock `IAccountingPolicy`.
**Database:** `Accounts`, `JournalEntries`, `JournalEntryLines` (CHECK: exactly one of debit/credit > 0; amounts ≥ 0; FK account), `IdempotencyRecords`; `decimal(19,4)` verified for all money columns.
**API:** E146–E151 (chart of accounts), E152–E156 (draft CRUD), E157 (validate), E160–E163 (lines).
**Testing**
- Unit (QA1 + devs): balanced/unbalanced entries, single-sided line rule, ≥ 2 lines, zero-amount lines, decimal precision (e.g., 0.1+0.2 style cases), account hierarchy cycle.
- Integration: idempotent replay/mismatch/in-progress; concurrency conflict on a draft entry.
- API: validation 422 for unbalanced validate; 403 for non-Finance.
- Target: Domain Accounting code coverage ≥ 95%.
**Deliverable:** Draft journal entries and chart of accounts; idempotency framework proven.

### Day 14 — Posting, reversal, ledger, balances, trial balance
**Backend**
- (BE1) **Post** (`Draft → Posted`): atomic transaction = status change + ledger availability + audit + outbox + idempotency record (SRS-JE-004); unbalanced → 422 (SRS-JE-005); inactive account → rejected; sequential unique entry number (A-19); `JournalEntryPosted` event; **idempotency required** (SRS-API-009); re-post → 422 (natural idempotency).
- (BE1) **Posted immutability** (SRS-JE-002/003, A-14): edit/delete after posting → 409; **Reverse** creates a counter-entry with swapped debit/credit, original status Reversed, link `reverses`, reason required; **idempotency required**; reverse twice → 422.
- (BE2) Ledger as a **view of posted lines** per account/date range (no separate table, DB §3.11), running balance; account balance as-of date derived from posted lines (no stored balances, DB §10); trial balance for a date/period with Σdebit = Σcredit flag and mismatch indicator (SRS-FR-058); source drill-down `GET /journal-entries/{id}/source` (SRS-FR-059).
- (BE2) Indexes on `JournalEntryLines(AccountId, EntryDate)` per DB §12.
**Database:** Indexes; entry number sequence; `reverses` self-reference; unique `(Entry, LineOrder)`.
**API:** E158 (post), E159 (reverse), E164 (source), E165, E166–E167, E168.
**Testing** (financial suite begins)
- Unit: posting rules, reversal correctness (net effect on every account = 0), immutability.
- Integration: post a balanced entry → appears in ledger; trial balance balances after N random balanced entries; **ledger Σ = account balance**; drafts never appear in ledger/balances.
- Concurrency: two simultaneous posts of the same entry → exactly one succeeds.
- Property test (optional, FsCheck): any set of balanced entries ⇒ trial balance balanced.
- Authz: Management read-only (view) on ledger/trial balance, no post.
**Deliverable:** Complete accounting engine and read models.

### Day 15 — Invoices (core)
**Backend**
- (BE1) `Invoice` aggregate + `InvoiceLine`: client required, optional contract/contracted-service/assignment link; ≥ 1 line at issue; quantity > 0, unit price ≥ 0, tax ≥ 0, discount ≥ 0, discount ≤ subtotal + tax (SRS-INV-005); **`InvoiceCalculator` domain service** with `IRoundingPolicy` (A-12): Subtotal = Σ lines, **Total = Subtotal + Tax − Discount** (BRU-02); totals computed by backend only; client-supplied `subtotal/total/totalPaid/remainingBalance/status` → 400 (SRS-INT-002).
- (BE1) Draft CRUD, add/update/remove lines (Draft only), `POST /invoices/calculate` preview, `GET /invoices/{id}/lines`, `GET /invoices/{id}/balance` (Remaining = Total − Σ valid payments, derived, BRU-03); rowversion required; number generator (A-19); **CreateInvoice requires idempotency**.
- (BE2) Query side: list/get with filters (client, status, dates, overdue), scope by role (Finance/Management view).
**Database:** `Invoices` (unique number, client FK, status, subtotal/tax/discount/total, version), `InvoiceLines` (invoice FK, optional ContractService FK).
**API:** E116–E124, E128 (balance).
**Testing**
- Unit (QA1 owns the table): **calculation matrix**: no tax/discount; tax only; discount only; discount > subtotal+tax → rejected; many lines with 3-decimal prices; rounding boundary values; zero-value invoice; total ≥ 0.
- Integration: create invoice twice with same idempotency key → one invoice; edit after issue blocked (next day); concurrent line edits → 409.
- API: 400 for backend-controlled fields in request; 422 for rule violations.
**Deliverable:** Draft invoices with correct, backend-calculated totals.

### Day 16 — Invoice issue / cancel / credit; Payments
**Backend**
- (BE1) **Issue** (Draft → Issued): due date ≥ issue date; Draft valid; **journal entry created inside the same transaction** via `IAccountingPolicy` (A-13) and posted; invoice locked for edits (BRP-07); audit; `InvoiceIssued`; idempotency required; version check. Journal trace endpoint (E129).
- (BE1) **Cancel** (A-16): reason required; blocked if non-reversed payments exist; creates reversal of the receivable entry; `Cancelled`. **Credit** (E127, Should, last): cancel + counter-entry; descope first if behind.
- (BE2) `Payment` aggregate: belongs to one invoice; amount > 0; date not future; **amount ≤ remaining balance** (A-15, BRP-06); rejected on Draft/Cancelled invoices (SRS-PAY-008); **one transaction** = payment + invoice balance/status (PartiallyPaid/Paid) + journal entry (Dr Cash/Bank, Cr AR) + audit + outbox + idempotency record (SRS-PAY-004); `PaymentReceived`; **idempotency required** (SRS-PAY-006); invoice row concurrency token updated on every payment (SRS-PAY-009).
- (BE2) **Reverse payment** (SRS-FR-045): reason required; counter-record (status Reversed, `reversalOf`), accounting reversal entry, balance and status restored; reverse twice → 422; idempotency + version required.
**Database:** `Payments` (invoice FK, status, `reversalOf` self-FK, unique idempotency key per user/operation), `JournalEntries.SourceType/SourceId` populated for Invoice/Payment.
**API:** E125, E126, E127, E129, E130–E134.
**Testing** (financial suite, the critical day)
- Unit: payment rules (amount > 0, ≤ remaining, status gates), status derivation (Issued → PartiallyPaid → Paid), reversal restores balance.
- Integration: issue → journal entry exists, balanced, source = invoice; pay → entry Dr Cash/Cr AR; **invoice remaining = total − Σ payments = AR ledger movement**; cancel blocked with payment; failure injected after payment insert but before commit ⇒ nothing persisted (atomicity, SRS-ERR-003).
- Idempotency: replay returns identical response and no second payment/entry; same key different amount → 409.
- Concurrency: two parallel payments totalling more than the balance → at most one wins (**stress test 20 parallel requests**).
- Authz: only Finance records/reverses; Management read-only.
**Deliverable:** Invoice → Payment → Journal Entry flow atomic and consistent.

### Day 17 — Expenses, reconciliation, overdue
**Backend**
- (BE2) `ExpenseCategory` (unique name, active, optional expense-account mapping) and `Expense` (amount > 0, date not future, category required, optional contract/assignment/department link, recorded-by, status Recorded/Approved/Rejected per A-20); **journal entry on recording** via `IAccountingPolicy` (Dr Expense account, Cr Cash/Bank) inside the transaction; edit after accounting impact controlled (SRS-EXP-006); `ExpenseRecorded` event (anomaly job hook for S4); receipt via Documents (E107 reuse, SRS-FR-050).
- (BE1) **Reconciliation** `GET /accounting/reconciliation`: Σ open invoice balances vs AR ledger balance; Σ payments vs cash movement; reports differences (Arch §12.5, API E169).
- (BE1) **Overdue evaluation** application service (SRS-FR-044, BRP-08): marks Issued/PartiallyPaid with remaining > 0 and past due as Overdue, raises `InvoiceOverdue`; callable from tests now, scheduled in S4 D2.
- (TL) Review of all S3 money code; verify audit entries for issue/cancel/credit/payment/reverse/post (SRS-AUD-001, SRS-AUTHZ-009 sensitive operations).
**Database:** `ExpenseCategories`, `Expenses` (category FK, optional context FKs, version), `JournalEntries.SourceType = Expense`.
**API:** E135–E145, E169.
**Testing**
- Unit: expense validation, overdue rule (due date boundary: due today is not overdue), reconciliation calculator.
- Integration: expense → balanced entry referencing expense; reconciliation = 0 difference after full invoice/payment/expense scenario; reconciliation detects a deliberately corrupted row (negative test).
- API: category management permissions; approve/reject transitions (Should).
**Deliverable:** Expenses with accounting impact; reconciliation endpoint; overdue logic ready.

### Day 18 — Financial hardening, regression, Sprint 3 close
**Backend:** Fix defects; performance sanity on ledger/trial balance with seeded data (e.g., 10k lines): add/adjust indexes; code cleanup; confirm every sensitive operation is audited and has an explicit permission (post, record payment, cancel invoice, change permissions, change contract status; SRS-AUTHZ-009).
**Database:** Index review against DB §12 (invoice by client/status/due date; payments by invoice; journal lines by account/date; audit by entity); migrations upgrade test S2 → S3.
**API:** Postman collection v3 including idempotency and concurrency requests; OpenAPI review of financial endpoints (headers `Idempotency-Key`, `version`).
**Testing**
- **Financial regression pack** (see §21): full invoice/payment/ledger/trial-balance scenario set.
- **E2E slice #2:** Client → Contract → Invoice (3 lines, tax, discount) → Issue → partial payment → remaining payment → Paid → reverse last payment → re-pay; expenses recorded; trial balance balanced; reconciliation difference = 0.
- Regression S1 + S2 suites; security pass on money endpoints (Employee/Sales/HR → 403; Management cannot mutate).
- Bug verification and triage.
**Ceremonies:** Sprint Review (demo of E2E #2 with ledger) + Retrospective.
**Deliverable:** Sprint 3 gate passed (§28).

### Sprint 3 Testing Summary
| Type | Scope | Automated |
| --- | --- | --- |
| Unit | Journal balancing, invoice calculation matrix, payment rules, status derivation, reversal logic, overdue, reconciliation | Yes (target ≥ 95% on Accounting/Billing domain) |
| Integration | Atomic issue/payment/post/reverse, audit-in-transaction, outbox rows, ledger/AR consistency | Yes |
| API | E116–E169 (happy, 400/401/403/404/409/422) | Yes |
| Idempotency | Replay, mismatch, in-progress, missing key on 5 required endpoints | Yes |
| Concurrency | Parallel payments, parallel post, stale version on invoice/entry/expense | Yes |
| Security | Money endpoints role matrix, backend-controlled fields rejected | Yes + manual |
| E2E | Invoice → Payment → Ledger | Yes |
| Regression | S1 + S2 | Yes |

### Sprint 3 Deliverables
54 endpoints (all built; E127 only if the gate was met first) · accounting engine · idempotency + concurrency proven · financial regression pack · E2E #2 · Postman v3.

### Sprint 3 Definition of Done / Exit Criteria
Project DoD (§27) **plus** the financial DoD in §21; exit criteria = **Gate 3** (§28).

---

## 12. Sprint 4 — Detailed Plan (Days 19–24, Weeks 7–8)

### Sprint Goal
Deliver the remaining platform capabilities (events/notifications/SignalR, reports, dashboards, jobs, AI) by **Day 21**, then spend **Days 22–24 only on stabilization**: regression, E2E, security, financial reconciliation, performance sanity, documentation and release.

### Sprint Objectives
1. Outbox dispatcher and event handlers; notification persistence; SignalR hub.
2. Reports, KPIs, dashboards read from posted accounting data only (BRU-04).
3. Background processing, scheduled jobs; AI analysis grounded in trusted data.
4. **Feature freeze D21.** Full test cycle, bug fixing, release.

### Features and Requirements
| Area | Requirements | Endpoints |
| --- | --- | --- |
| Events & notifications | SRS-FR-077/078/080, SRS-RT-001…013, Arch §16–18 | E184–E188 + hub `/hubs/notifications` |
| Reports | SRS-FR-060…068, SRS-NFR-010 | E170–E173, E175–E178 (E174 deferred, E179 Could) |
| Dashboards | SRS-FR-069, SRS-FR-084 (Could) | E180–E183 |
| Background jobs | SRS-FR-083, SRS-BG-001…007 | E191–E194 |
| AI | SRS-FR-071…076, SRS-AI-001…010, BRU-08/09/10 | E195–E201 |
| Audit review | SRS-FR-082 | built in S1; extended for AI/job events |

### Dependencies
- Hard: Sprint 3 gate (trusted ledger data for reports/AI).
- Hard order within sprint: outbox dispatcher → notifications → jobs → AI; reports before dashboards before AI context.
- Decisions: A-22 AI provider on **D19**; A-28 aging buckets on D19.

### Risks
| Risk | Mitigation |
| --- | --- |
| Heaviest integration load of the project | Pre-built outbox collection (S1) and overdue logic (S3); TL pairs on events/SignalR/jobs; scope-cut ladder |
| AI provider access, cost, latency, instability | `IAiProvider` port + **deterministic fake** for all automated tests; real provider only in 1 smoke test and manual checks; timeout + circuit breaker |
| AI output contains numbers not in context | `AiOutputValidator`; facts block assembled by backend, never copied from model text (A-23) |
| Slipping into D22–D24 | **Hard feature freeze at end of D21**; anything unfinished is cut (ladder) and logged as known gap |

### Day 19 — Outbox dispatcher, notifications, SignalR, report core
**Backend**
- (TL) Outbox dispatcher (hosted worker): picks pending rows after commit, dispatches via MediatR notifications, retries failed rows, never reverses business commits (SRS-INT-007); event catalog handlers (Arch §16.2).
- (TL) Notification module: `Notification` + `UserNotification`; recipient resolver per BRD tables (A-31); persisted types N-01…N-15, N-17, N-18 (SRS-RT-010); persist **first**, then push (SRS-RT-006); handlers for TaskAssigned, TaskStatusChanged, AssignmentCreated, PaymentReceived, InvoiceIssued/Overdue, JournalEntryPosted, ContractStatusChanged, PermissionChanged.
- (TL) SignalR hub `/hubs/notifications`: JWT via `access_token` query string, rejected if unauthenticated (SRS-RT-002), per-user groups (SRS-RT-003), reconnect + fetch unread (SRS-RT-008/009), failure never fails business operation (SRS-RT-007), content limited to recipient's authorization (DB §3.13).
- (BE1) Reports (all read from posted ledger/reconciled data): revenue, expense, P&L, trial-balance report, A/R + aging (A-28).
- (BE2) Notification REST queries: list, get, mark read, mark all read, unread-count (own only).
**Database:** `Notifications`, `UserNotifications` (unique `(Notification, User)`), outbox indexes; no tables for reports (calculated).
**API:** E184–E188, hub, E170, E171, E172, E173, E176.
**Testing**
- Unit: recipient resolver, report calculators (revenue, P&L from fixed ledger fixtures; aging buckets boundary 30/31, 60/61, 90/91 days).
- Integration: business commit succeeds when handler throws; outbox retry; notification persisted before push; user sees only own notifications.
- SignalR tests: unauthenticated connection rejected; user A does not receive user B's messages; reconnect delivers persisted unread.
- Report consistency: **Revenue report = revenue accounts' ledger movement**; **P&L = Revenue − Expense from ledger**; trial balance report = E168.
**Deliverable:** Events → notifications → SignalR working; core financial reports.

### Day 20 — Background jobs, KPIs, dashboards, remaining reports
**Backend**
- (BE1) Background infrastructure (A-21): `BackgroundJob` entity (type, requester, scope summary, state Queued/Running/Succeeded/Failed/Cancelled, attempts, timestamps, error summary, result reference, correlation id); `BackgroundService` worker with limited concurrency; authorization context captured at submission and **re-evaluated at execution** (SRS-BG-002); transient retry with exponential backoff, non-transient fail immediately (SRS-BG-003); cancel Queued jobs; job completion notification N-17; `IBackgroundJobScheduler` port.
- (BE1) Scheduled jobs: overdue detection (SRS-FR-044, daily), idempotency-record purge (A-08), outbox sweep.
- (BE2) Cash-flow report (E175), financial KPIs (E177: from ledger), operational KPIs (E178: from tasks/assignments, scoped), dashboards for Management/Finance/Manager/Employee (E180–E183: composed from existing report/KPI services, no new calculations, no cache A-29); optional `POST /reports/generate` (E179, Could) as a job.
- (TL) Dashboard live-refresh message (`DashboardRefreshRequested`, SRS-FR-084, **Could**) only if time remains; `TaskStatusUpdated` push (SRS-RT-013, Should).
**Database:** `BackgroundJobs`, optional `ReportRun` (only if E179 built).
**API:** E191–E194, E175, E177, E178, E180–E183, (E179).
**Testing**
- Unit: KPI formulas (fixtures), job state machine, retry/backoff policy.
- Integration: job lifecycle (Queued → Running → Succeeded); deactivated requester → job Failed (SRS-BG-002); cancel Queued job; overdue job flips only correct invoices (due today not overdue; fully paid not overdue); purge job removes only expired keys.
- API: jobs visible to requester only (own jobs); dashboards per-role authorization (Employee dashboard only own).
- Dashboard numbers equal underlying report numbers (single source of truth test).
**Deliverable:** Jobs, scheduler, KPIs and dashboards.

### Day 21 — AI + FEATURE FREEZE
**Backend**
- (BE1) AI core: `IAiProvider` port + fake + one real adapter (timeout, circuit breaker); `AiContextBuilder` using **only** scoped, posted data (reuses report/KPI services); instructions fixed server-side, user free-text `question` delimited as untrusted data (SRS-AI-007); minimum-necessary context (SRS-AI-008); `AiOutputValidator`: every number in output must exist in context or be marked estimate (SRS-AI-004, A-23); result = `calculatedFacts` (backend-assembled, with source/period) + `aiCommentary` (labelled) (SRS-AI-003); AI module has **no write repositories** (SRS-AI-009).
- (BE1) Endpoints: financial analysis (Must), request/job/result retrieval via `/ai/jobs` (E199–E201); all submissions `202` + job id, authorized with `Ai.*.Request` **before** context is built (SRS-AI-005), `AIRequest` audited (SRS-AI-010), `AIResult` stored with expiry (A-24).
- (BE2) Report summary (E198), cash-flow forecast (E197; deterministic, `isEstimate`, A-26), anomaly detection (E196; backend rule/statistical detector + `AnomalyFlag`, A-25; triggered also by `ExpenseRecorded`).
- (TL) **Freeze check:** merge only fixes from now on; open Should/Could items are formally cut and recorded in the release notes ("Known gaps").
**Database:** `AIRequests`, `AIResults` (with expiry), `AnomalyFlags` (Open/Reviewed/Dismissed).
**API:** E195–E201.
**Testing** (QA written in parallel, using the fake provider)
- Unit: `AiOutputValidator` (number present / absent / estimate-labelled), context builder scope filter, forecast calculator.
- Integration: AI job end-to-end with fake provider; **provider failure → job Failed, no fabricated result, no effect on financial data** (SRS-AI-006, SRS-INT-007); validator rejection path.
- Security (AI): prompt-injection strings in `question` do not change instructions or leak data; Finance-restricted scope respected; unauthorized analysis type → 403 with no data disclosure (SRS-AI-005); AI cannot modify data (DB row counts unchanged before/after).
- Single smoke test against the real provider (manual or gated).
**Deliverable:** AI endpoints complete. **Feature freeze: Day 21.**

### Day 22 — Full regression, E2E, security (no new features)
**Backend:** Fix defects found by regression; strictly bug fixes and refactoring; remove dead code; review logging (no secrets/PII, SRS-NFR-012).
**Database:** Verify migrations from empty DB and from S3 DB; index/query-plan review for the 5 heaviest queries (ledger, trial balance, AR aging, dashboards, audit search).
**API:** Final OpenAPI pass (all built endpoints documented with examples); Postman collection final.
**Testing**
- **Full automated regression** (S1 → S4) + full manual API pass of Must endpoints.
- **E2E master scenario** (§22): Lead → … → Invoice → Payment → Accounting → Reports → Dashboard → AI.
- **Security suite** (§20): auth, authz matrix for all 205 endpoints, data-scope, token behaviour, sensitive operations audited, AI scope.
- Bug triage; every Sev-1/Sev-2 assigned.
**Deliverable:** Defect list triaged; E2E scenario executed end to end.

### Day 23 — Financial reconciliation, performance sanity, bug fixing
**Backend:** Fix Sev-1/Sev-2/Sev-3 defects; code cleanup; refactor; final code review of money code and AI code; update backend README, setup guide, configuration reference (all assumptions A-xx listed).
**Database:** Seed script for demo; backup/restore note; verify unique/check constraints (DB §5, §11).
**API:** Check error envelope consistency across modules (400/401/403/404/409/422/500).
**Testing**
- **Financial reconciliation run (§21):** after the E2E dataset + 1,000 randomly generated invoices/payments/expenses, confirm trial balance balanced, AR = Σ remaining, ledger = Σ posted lines, all journal entries trace to a source, reports equal ledger.
- **Performance sanity** (3 scenarios, optional k6): list invoices (paged), trial balance with large ledger, dashboard; compare to assumed local targets (SLA is TBD, SRS-NFR-003 → record baseline numbers only).
- Retest of fixed bugs; regression after each fix batch.
**Deliverable:** Financial reconciliation clean; performance baseline recorded; open Sev-1/Sev-2 = 0.

### Day 24 — Release readiness, demo, retrospective
**Backend:** Final merge; tag release `v1.0-backend`; configuration for deployment (env settings, secrets from environment, HTTPS, CORS origins, rate limits, security headers) (SRS-NFR-001); final README.
**Database:** Final migration bundle; seed/demo data; migration rollback notes.
**API:** Publish OpenAPI + Postman collection to the frontend team; document endpoint status (built / deferred: E041, E174).
**Testing:** Final smoke test on a clean deployment; final regression; sign-off of release checklist (§30).
**Ceremonies:** Final demo (full lifecycle through AI), Sprint Review, project retrospective.
**Deliverable:** Backend release candidate accepted. **Gate 4 passed (§28).**

### Sprint 4 Testing Summary
| Type | Scope | Automated |
| --- | --- | --- |
| Unit | Report/KPI calculators, aging, job state machine, AI validator, forecast | Yes |
| Integration | Outbox dispatch/retry, notifications, jobs, AI job with fake provider | Yes |
| SignalR | Auth, per-user isolation, reconnect | Yes |
| API | E170–E201 | Yes |
| Security | Full authz matrix (205 endpoints), AI security, scope | Yes + manual |
| Financial | Reconciliation run, reports vs ledger | Yes |
| E2E | Master lifecycle | Yes + manual walkthrough |
| Regression | Complete S1–S4 | Yes |
| Performance sanity | 3 scenarios, baseline only | Optional (k6) |

### Sprint 4 Deliverables
30 endpoints in scope (29 built; E174 deferred) + hub · outbox/notifications/SignalR · reports, KPIs, dashboards · jobs · AI · full test report · OpenAPI + Postman · release notes with known gaps · release tag.

### Sprint 4 Definition of Done / Exit Criteria
Project DoD (§27); exit criteria = **Gate 4** (§28).

---

## 13. Complete Daily Calendar

| Week | Day | Sprint | Backend | Database | API | Testing | Deliverable |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | D1 | S1 | Solution, layers, CI, base types, error/response envelopes, logging | Baseline migration, audit-column interceptor | E203 skeleton | Test infra (WebApplicationFactory, Testcontainers, Respawn), architecture tests | CI green, smoke test |
| 1 | D2 | S1 | Identity, JWT, refresh rotation, lockout, pipeline behaviors | Identity tables, RefreshToken | E001–E005 | Auth unit + integration + API tests | Login/refresh/logout work |
| 1 | D3 | S1 | Roles, permissions, evaluator, users admin, last-admin rule | Role/Permission/UserRole/RolePermission + seed | E006–E020 | Authz matrix harness, JWT tampering tests | RBAC end to end |
| 2 | D4 | S1 | Departments, Employees, data-scope skeleton, pagination/filter/version conventions | Departments, Employees, user↔employee link | E021–E033 | Org unit/integration/API; harness extended | Organization complete |
| 2 | D5 | S1 | Audit behavior (same transaction), outbox collection, Service catalog, health, OpenAPI | AuditLogs, OutboxMessages, Services | E189–E190, E061–E066, E202–E205 | Audit atomicity, append-only, health, catalog tests | Audit + outbox proven |
| 2 | D6 | S1 | Hardening, refactor, seed data | Index review, migration check | Postman v1 | S1 regression, security pass | **Gate 1**; Sprint 1 review/retro |
| 3 | D7 | S2 | Leads, CRM activities, Clients | Leads, CrmActivities, Clients | E034–E040, E051–E060 | Lead/client state & protection tests | Lead + Client modules |
| 3 | D8 | S2 | Opportunities, conversion, Contracts | Opportunities, Contracts | E042–E050, E067–E076 | Conversion chain, contract transitions, concurrency | Lead→Client→Draft contract |
| 3 | D9 | S2 | Contracted services, Assignments | ContractServices, Assignments | E077–E090 | Active-contract guards, assignment machine | Contract→Assignment |
| 4 | D10 | S2 | Tasks, progress, workload, billable-ready flag | Tasks, TaskStatusHistory | E091–E100, E033 | Task machine, scope, concurrency, progress | Task lifecycle |
| 4 | D11 | S2 | Documents + storage port, Timesheets | Documents, DocumentLinks, Timesheets | E101–E115 | Parent-entity access, upload abuse, timesheet rules | Docs + timesheets |
| 4 | D12 | S2 | Hardening, event/audit coverage review | Index review, migration check | Postman v2 | **E2E #1** (Lead→Task), S1 regression | **Gate 2**; Sprint 2 review/retro |
| 5 | D13 | S3 | Chart of accounts, journal domain, idempotency + concurrency infra | Accounts, JournalEntries/Lines, IdempotencyRecords | E146–E157, E160–E163 | Journal balancing, idempotency, decimal tests | Draft entries + idempotency |
| 5 | D14 | S3 | Posting, reversal, ledger, balances, trial balance | Indexes, entry sequence | E158, E159, E164–E168 | Posting/reversal, trial balance, concurrent post | Accounting engine |
| 5 | D15 | S3 | Invoice aggregate, calculator, draft CRUD, lines | Invoices, InvoiceLines | E116–E124, E128 | Calculation matrix, idempotent create | Correct invoice totals |
| 6 | D16 | S3 | Issue/cancel/credit, Payments, reversal (atomic with journal) | Payments, source refs | E125–E127, E129, E130–E134 | Atomicity, idempotency, parallel payments | Invoice→Payment→Journal |
| 6 | D17 | S3 | Expenses, reconciliation, overdue evaluation, money-code review | ExpenseCategories, Expenses | E135–E145, E169 | Expense entries, reconciliation, overdue boundary | Expenses + reconciliation |
| 6 | D18 | S3 | Hardening, perf sanity, audit coverage | Index review, migration check | Postman v3 | **Financial regression pack, E2E #2** | **Gate 3**; Sprint 3 review/retro |
| 7 | D19 | S4 | Outbox dispatcher, notifications, SignalR, core reports | Notifications, UserNotifications | E184–E188, hub, E170–E173, E176 | SignalR auth/isolation, handler failure isolation, report=ledger | Events→notifications→SignalR; reports |
| 7 | D20 | S4 | Background jobs, schedulers, KPIs, dashboards, cash flow | BackgroundJobs | E191–E194, E175, E177–E178, E180–E183 | Job lifecycle/auth context, dashboard=report | Jobs + dashboards |
| 7 | D21 | S4 | AI orchestration, validator, forecast, anomaly; **freeze** | AIRequests, AIResults, AnomalyFlags | E195–E201 | AI validator, injection, failure isolation, read-only proof | AI complete; **feature freeze** |
| 8 | D22 | S4 | Bug fixing only | Migration verification | OpenAPI/Postman final | **Full regression, E2E master, security suite** | Triaged defect list |
| 8 | D23 | S4 | Bug fixing, cleanup, docs | Seed/demo data, constraint verification | Error-envelope consistency | **Financial reconciliation, perf sanity**, retest | Sev-1/2 = 0 |
| 8 | D24 | S4 | Release tag, deployment config, README | Final migration bundle | Publish OpenAPI + Postman | Final smoke + regression, checklist sign-off | **Gate 4**; final demo/retro |

---

## 14. Backend Implementation Breakdown

For every module: **what** is built, **key rules**, **events**, **build order**. Dev ownership is in §25.

| Module | Aggregates / services | Key rules (source) | Domain events | Sprint · Day |
| --- | --- | --- | --- | --- |
| Foundation | Pipeline behaviors, `Result`, envelopes, `IClock`, `Money`, exception mapping | SRS-CQRS-003/005, SRS-ERR-001/002 | n/a | S1 · D1–D2 |
| Authentication | `ApplicationUser`, `RefreshToken`, `TokenService` | Single-use rotating refresh; generic login error; lockout; hashed tokens only | n/a (audited security events) | S1 · D2 |
| Authorization | `Role`, `Permission`, `IPermissionEvaluator`, `IDataScopeResolver` | Permission then scope then validate then execute; 401/403/404 semantics; last-admin protection | `PermissionChanged` | S1 · D3–D4 |
| Organization | `Department`, `Employee` | Unique code/email; inactive cannot receive tasks; cycle check | none in the event catalog | S1 · D4 |
| Services | `Service` | Unique code | n/a | S1 · D5 |
| Audit | `AuditLog`, `AuditBehavior` | Same transaction; append-only; no secrets | n/a | S1 · D5 |
| CRM | `Lead`, `Opportunity`, `CrmActivity` | Qualified lead → opportunity only; Won requires value/service; reason on lose/disqualify | `LeadQualified`, `OpportunityConverted` | S2 · D7–D8 |
| Clients | `Client` | No delete with history; duplicate rule | `ClientCreated` | S2 · D7–D8 |
| Contracts | `Contract`, `ContractService` | Valid transitions; ≥ 1 service to activate; rowversion; history | `ContractCreated`, `ContractStatusChanged` | S2 · D8–D9 |
| Operations | `Assignment`, `Task`, `TaskStatusHistory`, `ProgressCalculator` | Active contract only; one manager; one assignee; only assignee/manager changes status; completion guard | `AssignmentCreated`, `TaskAssigned`, `TaskStatusChanged`, `TaskCompleted`, `AssignmentCompleted` | S2 · D9–D10 |
| Documents | `Document`, `DocumentLink`, `IFileStorage` | Access = parent entity; validation; soft delete; audited | n/a | S2 · D11 |
| Timesheets | `Timesheet` | Hours > 0, no future date, own task | n/a | S2 · D11 |
| Accounting | `Account`, `JournalEntry`, `JournalEntryLine`, `IAccountingPolicy`, ledger/balance/trial-balance queries, `ReconciliationService` | Σdebit = Σcredit; posted immutable; reversal by counter-entry; ledger = posted lines only | `JournalEntryPosted` | S3 · D13–D14, D17 |
| Idempotency/Concurrency | `IdempotencyBehavior`, rowversion mapping | Same key+payload replays; mismatch 409; stale version 409 | n/a | S3 · D13 |
| Invoicing | `Invoice`, `InvoiceLine`, `InvoiceCalculator`, `IRoundingPolicy` | Total = Subtotal + Tax − Discount; edit locked after issue; backend-only totals | `InvoiceCreated`, `InvoiceIssued`, `InvoiceOverdue` | S3 · D15–D16 |
| Payments | `Payment` | ≤ remaining balance; atomic with invoice + journal; reversal never deletes | `PaymentReceived` | S3 · D16 |
| Expenses | `ExpenseCategory`, `Expense`, `AnomalyFlag` (S4) | Amount > 0; category required; accounting entry | `ExpenseRecorded` | S3 · D17 |
| Notifications | `Notification`, `UserNotification`, `RecipientResolver`, outbox dispatcher | Persist before push; failures isolated | consumes all events | S4 · D19 |
| SignalR | `NotificationsHub`, `INotificationPublisher` | Authenticated; per-user groups | n/a | S4 · D19 |
| Reporting | Report query services (revenue, expense, P&L, AR/aging, cash flow, trial balance, KPIs) | Source = posted ledger or reconciled data only | n/a | S4 · D19–D20 |
| Dashboards | Composition of report/KPI services | No independent calculations | `DashboardRefreshRequested` (Could) | S4 · D20 |
| Background | `BackgroundJob`, worker, scheduler | Auth context re-evaluated at run; retry; no financial posting as background job | n/a | S4 · D20 |
| AI | `IAiProvider`, `AiContextBuilder`, `AiOutputValidator`, `AIRequest`, `AIResult` | Read-only; scoped; numbers from backend only; validation; injection-safe | n/a | S4 · D21 |

---

## 15. API Implementation Plan

Every endpoint ID is covered exactly once. Priority per §7.2.

| Group (API §) | Endpoints | Count | Impl. sprint · days | Test sprint | Priority |
| --- | --- | -: | --- | --- | --- |
| Authentication (§11) | E001–E005 | 5 | S1 · D2 | S1 (re-tested every sprint via login) | Must (E005 Should) |
| Users / Roles / Permissions (§12) | E006–E020 | 15 | S1 · D3 | S1 | Must (E015, E017 Should) |
| Organization — departments (§13.1) | E021–E026 | 6 | S1 · D4 | S1 | Must |
| Organization — employees (§13.2) | E027–E033 | 7 | S1 · D4 (E033 wired S2 · D10) | S1/S2 | Must (E033 Should) |
| Services catalog (§15.1) | E061–E066 | 6 | S1 · D5 | S1 | Should (dependency-elevated) |
| Audit (§27) | E189–E190 | 2 | S1 · D5 | S1, extended S4 | Must |
| Health & System (§30) | E202–E205 | 4 | S1 · D5 | S1, S4 | Technical |
| CRM — leads (§14.1) | E034–E041 | 8 | S2 · D7 | S2 | Must (E041 Future/TBD, not built) |
| CRM — opportunities (§14.2) | E042–E050 | 9 | S2 · D8 | S2 | Must (E049 Should) |
| CRM — clients (§14.3) | E051–E057 | 7 | S2 · D7 | S2 | Must (E057 Should) |
| CRM — activities (§14.4) | E058–E060 | 3 | S2 · D7 | S2 | Should |
| Contracts (§15.2) | E067–E076 | 10 | S2 · D8 | S2 | Must (E076 Should) |
| Contracted services (§15.3) | E077–E082 | 6 | S2 · D9 | S2 | Must (E082 Should) |
| Assignments (§16.1) | E083–E091 | 9 | S2 · D9–D10 | S2 | Must |
| Tasks, workload, performance (§16.2–16.3) | E092–E100 | 9 | S2 · D10 | S2 | Must (E098–E099 Should, E100 Could) |
| Documents (§17) | E101–E108 | 8 | S2 · D11 | S2 | Must (E101–E103, E105); Should (rest) |
| Timesheets (§18) | E109–E115 | 7 | S2 · D11 | S2 | Should (E114–E115 Could) |
| Chart of accounts (§22.1) | E146–E151 | 6 | S3 · D13 | S3 | Must |
| Journal entries (§22.2) | E152–E164 | 13 | S3 · D13–D14 | S3 | Must |
| Ledger, balances, trial balance (§22.3–22.5) | E165–E168 | 4 | S3 · D14 | S3 | Must |
| Reconciliation (§22.6) | E169 | 1 | S3 · D17 | S3 | Should |
| Invoices (§19) | E116–E129 | 14 | S3 · D15–D16 | S3 | Must (E120, E126, E127 Should) |
| Payments (§20) | E130–E134 | 5 | S3 · D16 | S3 | Must (E132, E134 Should) |
| Expenses (§21) | E135–E145 | 11 | S3 · D17 | S3 | Must (categories partly Should; E144–E145 Should) |
| Reports (§23) | E170–E179 | 10 | S4 · D19–D20 | S4 | Must (E175, E178 Should; E179 Could; E174 Future/TBD) |
| Dashboards (§24) | E180–E183 | 4 | S4 · D20 | S4 | Must (E180–E181), Should (E182–E183) |
| Notifications (§25) | E184–E188 | 5 | S4 · D19 | S4 | Should |
| SignalR hub (§26) | `/hubs/notifications` | 1 hub | S4 · D19 | S4 | Must (delivery SRS-FR-077) |
| Background jobs (§28) | E191–E194 | 4 | S4 · D20 | S4 | Should (dependency-elevated for AI) |
| AI (§29) | E195–E201 | 7 | S4 · D21 | S4 | Must (E195, E199–E201); Should (E196–E198) |
| **Total** | | **205 + hub** | | | **Built: 203 (E041, E174 deferred)** |

---

## 16. Database Implementation Plan

Order follows entity dependencies (DB spec §4). Every migration is applied on a clean DB and as an upgrade in CI.

| Order | Domain | Entities | Key constraints / indexes | Sprint · Day |
| -: | --- | --- | --- | --- |
| 1 | Foundation | Audit columns, `OutboxMessage` (D5) | UTC `datetime2`, `decimal(19,4)` money convention | S1 · D1/D5 |
| 2 | Identity & Security | `User`, `Role`, `Permission`, `UserRole`, `RolePermission`, `RefreshToken` | Unique login; unique `(User,Role)`, `(Role,Permission)`; token hash unique; system roles protected | S1 · D2–D3 |
| 3 | Organization | `Department`, `Employee` | Unique dept name; unique employee code/email; `User.EmployeeId` unique | S1 · D4 |
| 4 | Audit | `AuditLog` | Append-only; indexes by entity, user, date | S1 · D5 |
| 5 | Contracts & Services (catalog) | `Service` | Unique code | S1 · D5 |
| 6 | CRM | `Lead`, `Opportunity`, `Client`, `CrmActivity` | Disqualify reason; opportunity→lead FK; client unique registration id | S2 · D7–D8 |
| 7 | Contracts | `Contract`, `ContractService` | Unique contract number; unique `(Contract,Service)`; rowversion | S2 · D8–D9 |
| 8 | Operations | `Assignment`, `Task`, `TaskStatusHistory` | Rowversion on Assignment/Task; history append-only. **`TaskAssignment` is not created** (DB §3.5 decision) | S2 · D9–D10 |
| 9 | Documents | `Document`, `DocumentLink` | Unique `(Document,target)`; soft delete | S2 · D11 |
| 10 | Timesheets | `Timesheet` | Hours > 0 check | S2 · D11 |
| 11 | Accounting | `Account`, `JournalEntry`, `JournalEntryLine`, `IdempotencyRecord` | Unique account code; CHECK one-sided line; unique entry number; index `(AccountId, EntryDate)`; unique `(user, operation, key)`. **No stored `AccountBalance` and no `GeneralLedger` table** (derived, DB §10) | S3 · D13–D14 |
| 12 | Billing | `Invoice`, `InvoiceLine` | Unique number; rowversion; totals consistency | S3 · D15 |
| 13 | Payments | `Payment` | `reversalOf` self-FK; unique idempotency key | S3 · D16 |
| 14 | Expenses | `ExpenseCategory`, `Expense` | Unique category name; amount > 0 | S3 · D17 |
| 15 | Notifications | `Notification`, `UserNotification` | Unique `(Notification,User)` | S4 · D19 |
| 16 | Background Jobs / Reporting | `BackgroundJob`, `ReportRun` (only if E179 is built) | Indexes by state/requester | S4 · D20 |
| 17 | AI | `AIRequest`, `AIResult`, `AnomalyFlag` | Result expiry; flag state | S4 · D21 |
| — | **Not built** | `FiscalPeriod` (A-18), `NotificationPreference` (A-32), `AccountBalance` snapshot, `TaskAssignment` | Conditional entities per DB spec | n/a |

---

## 17. Testing Strategy

### 17.1 Principles
1. **Test with the feature, not after it.** Each day's plan in §9–§12 lists its own tests; QA verifies the previous day's work on the next working day.
2. **Pyramid:** many unit tests on Domain/Application rules, fewer integration tests on real SQL Server, API tests per endpoint group, a small number of E2E scenarios.
3. **Real database for integration/API tests** (EF in-memory hides constraint, rowversion and transaction behaviour that matter here).
4. **Fake AI provider in all automated tests**; nothing in CI calls an external service.
5. **One regression suite grows each sprint**; it runs on every PR (fast subset) and nightly/at gate (full).

### 17.2 Test types and ownership
| Type | What it proves | Owner | Cadence |
| --- | --- | --- | --- |
| Unit | Domain rules, calculators, state machines, validators, accounting rules | Developers write; QA reviews and adds edge cases | Every PR |
| Integration | EF mapping, transactions, audit-in-transaction, outbox, idempotency, concurrency, event handlers, workers | QA1 + developers | Every PR (fast), full at sprint end |
| API | Every endpoint: happy, 400, 401, 403, 404, 409, 422 | QA1 (automated), QA2 (exploratory in Postman) | Daily on new endpoints |
| Security | AuthN/AuthZ, scope, tokens, sensitive operations, AI | QA2 + TL | Each sprint + D22 |
| Financial | Invoice math, allocation, balances, journals, trial balance, reversal, idempotency, concurrency | QA2 designs; QA1 automates | Sprint 3 daily; D18/D23 |
| Architecture | Layer/dependency rules | TL | Every PR |
| Regression | Nothing previously working broke | QA1 | Each gate; D22–D24 daily |
| E2E | Full lifecycle across modules | QA1 + QA2 | D12, D18, D22, D24 |
| Performance sanity | No pathological queries | QA1 | D18, D23 |

### 17.3 Coverage targets **[Recommendation]**
| Area | Target |
| --- | --- |
| Accounting + Billing + Payments domain/application | ≥ 95% line, 100% of BRU-01/02/03 rules |
| Other Domain/Application code | ≥ 80% line |
| Endpoints | 100% have happy + 401 + 403 tests; 100% of writes have a validation-failure test |
| State machines | 100% of valid and invalid transitions |

### 17.4 Test environments
| Environment | Use | Data |
| --- | --- | --- |
| Local | Developer runs | Seed data |
| CI | PR pipeline, Testcontainers SQL Server | Created per test run, Respawn reset |
| Shared QA | Manual/exploratory + Postman | Seed + scenario data |

### 17.5 Manual vs automated
| Manual | Automated |
| --- | --- |
| Exploratory testing per sprint (QA2, 1 session/sprint) | All unit/integration/API/authz-matrix/financial tests |
| Postman walkthrough of the lifecycle at gates | Architecture tests |
| Review of OpenAPI examples and error messages | E2E scenarios (coded as integration tests) |
| AI output quality sanity checks with the real provider | AI validator/security tests with fake provider |
| SignalR smoke from a test client | SignalR integration tests |

---

## 18. Test Automation Strategy

| Layer | Tooling | Notes |
| --- | --- | --- |
| Unit | xUnit + FluentAssertions + NSubstitute | Pure domain tests need no mocks; use builders for financial objects |
| Integration/API | `WebApplicationFactory<Program>` + Testcontainers (SQL Server) + Respawn | Shared fixture per test class collection; authenticated client helper `AsRole(Role.Finance)` |
| Authz matrix | Single parameterised test over permission seed × endpoint | Auto-extends when an endpoint is added; the main security safety net |
| SignalR | `Microsoft.AspNetCore.SignalR.Client` in integration tests | Auth, isolation, reconnect |
| Architecture | NetArchTest | Rules from Architecture §5.5 and API-layer rule (no EF/Domain in controllers) |
| Concurrency/idempotency | `Task.WhenAll` against the test server | 20 parallel payments; parallel post |
| Coverage | coverlet + ReportGenerator | Published as CI artifact; gates in §28 |
| CI | GitHub Actions | PR: build + fast tests (unit + selected integration) + architecture; nightly/gate: full |
| Manual API | Postman collection from OpenAPI; Newman is optional (not required) | Environment per role token |
| Optional | k6 (3 scenarios), FsCheck (journal/invoice properties) | Only if time allows; not on the critical path |

**Automation rules:** a bug that escaped is turned into a regression test before closing; tests do not depend on execution order; money assertions use exact `decimal` equality (no tolerance).

---

## 19. API Testing Matrix

**Standard cases applied to every endpoint** (not repeated in each row): `401` without/expired/invalid token · `403` for a role without the permission (authz matrix harness) · `404` for unknown or out-of-scope id (SRS-AUTHZ-008) · `400` for malformed or unknown/backend-controlled fields · `409` stale `version` where concurrency is required · pagination/filter/sort whitelisting on every list.

| Group | Impl. · Test sprint | Priority | Happy-path tests | Negative tests | Authorization tests | Important edge cases | Automation |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Authentication** (E001–E005) | S1 · S1 (+ every sprint) | Must | Login, refresh rotation, logout, me, change password | Wrong password (generic message), locked/inactive account, reused refresh token, weak new password | Public only for login/refresh; others need token | Lockout threshold and unlock window; token expiry boundary; refresh chain revocation | Automated + manual |
| **Users / Roles / Permissions** (E006–E020) | S1 · S1 | Must | Create user, assign/remove role, replace role permissions, list catalog | Duplicate login, employee already has account, unknown role | Admin only | Remove last Admin blocked; deactivated user's tokens die; permission change effective immediately | Automated |
| **Organization** (E021–E033) | S1 · S1/S2 | Must | CRUD departments/employees, activate/deactivate, open tasks | Duplicate name/code/email, missing department, hierarchy cycle | HR write; others per A-02 | Deactivate employee with open tasks (warning/flag); inactive department | Automated |
| **CRM** (E034–E060) | S2 · S2 | Must | Lead lifecycle, opportunity stages, conversion, client CRUD, activity | Invalid transitions, Lost/Disqualified without reason, Won without value/service, convert twice, delete client with history (409) | Sales own scope; others per A-03 | Duplicate client reuse via client-matches; opportunity from non-qualified lead | Automated |
| **Services & Contracts** (E061–E082) | S1/S2 · S1/S2 | Must (Services Should) | Service CRUD; contract create/activate/suspend/resume/complete/terminate; contracted service CRUD | Invalid transition pairs, terminate without reason, activate with no services, edit contracted service when not Draft | Sales/Management per BRD cells | Concurrent contract update (409); start > end; history record completeness | Automated |
| **Operations** (E083–E100) | S2 · S2 | Must | Assignment create/assign manager/hold/resume/cancel/complete, progress; task create/assign/status/history, workload | Assignment on non-Active contract; inactive assignee; invalid task transition; complete with open tasks | Employee own tasks only; Manager own assignments; Management | Progress with zero/cancelled tasks; two users updating same task (409); reassign manager audited | Automated |
| **Documents** (E101–E108) | S2 · S2 | Must/Should | Upload, list, metadata, download, associate, soft delete | Disallowed type, oversize, missing parent, path-traversal filename | Access follows parent entity; uploader/Manager delete | Document linked to two parents; download after soft delete → 404 | Automated + manual (large file) |
| **Timesheets** (E109–E115) | S2 · S2 | Should | Create, edit Draft, submit, list own | Hours ≤ 0, future date, task not assigned to user, edit after submit | Employee own; Manager review (Could) | Duplicate entry same task/day (allowed? behaviour documented); reject then resubmit | Automated |
| **Invoices** (E116–E129) | S3 · S3 | Must | Create, lines, calculate preview, issue, cancel, credit, balance, journal trace | Client-sent total/status (400), no lines at issue, due < issue, edit after issue, discount > subtotal+tax (422), duplicate Idempotency-Key with different body (409) | Finance write; Management view-only | Rounding boundaries; stale version; cancel with payment (blocked); issue twice (natural idempotency) | Automated (+ manual calc cross-check) |
| **Payments** (E130–E134) | S3 · S3 | Must | Record partial/full payment, list, get, reverse | Amount ≤ 0, > remaining (A-15), Draft/Cancelled invoice, missing Idempotency-Key (400), reverse twice (422) | Finance only; Management view | Exact full payment → Paid; 20 parallel payments; replay returns same body with replay header | Automated |
| **Expenses** (E135–E145) | S3 · S3 | Must/Should | Category CRUD, record expense, approve/reject, update | Amount ≤ 0, future date, inactive category, edit after accounting impact | Finance; Management per TBD (deny default) | Expense with contract/assignment link; receipt attached via Documents | Automated |
| **Accounting** (E146–E169) | S3 · S3 | Must | CoA CRUD; draft entry + lines; validate; post; reverse; ledger; balances; trial balance; source; reconciliation | Unbalanced post (422), single-line entry, both debit and credit on a line, inactive account, edit/delete posted (409), reverse twice (422) | Finance write; Management read | Back-dated entry; ledger running balance; trial balance after reversal; concurrent post | Automated (financial pack) |
| **Reports** (E170–E179) | S4 · S4 | Must/Should | Revenue, expense, P&L, AR + aging, cash flow, trial balance, KPIs | Invalid date range, unauthorized role (403), unknown report | Management/Finance; Manager scope on operational KPIs | Aging boundaries (30/31 days); empty period; report = ledger | Automated |
| **Dashboards** (E180–E183) | S4 · S4 | Must/Should | Each role dashboard | Wrong role (403) | Employee sees only own | Dashboard numbers = report numbers | Automated |
| **Notifications + SignalR** (E184–E188, hub) | S4 · S4 | Should / Must (hub) | List, get, read, read-all, unread count; live push | Reading another user's notification (404), unauthenticated hub connection | Own only | Offline then reconnect delivers unread; handler failure doesn't fail business op | Automated + manual client |
| **Audit** (E189–E190) | S1 · S1/S4 | Must | Search by user/entity/action/date/financial ref | Unauthorized (403), unknown id | Admin/Finance (A-33) | Audit exists for every sensitive op; no secrets in values | Automated |
| **Background Jobs** (E191–E194) | S4 · S4 | Should | List/status/result/cancel own jobs | Another user's job (404), cancel Running (per TBD semantics), result before completion | Requester only | Job fails if requester deactivated; retry count | Automated |
| **AI** (E195–E201) | S4 · S4 | Must/Should | Request each analysis (202 + job), poll, fetch result | Unauthorized type (403, no data leak), provider failure, validator rejection, injection text | Management/Finance per permission | Result = facts block + commentary; no number outside context; no data modified | Automated (fake provider) + manual |
| **Health/System** (E202–E205) | S1 · S1/S4 | Technical | Live/ready/aggregate, OpenAPI | Aggregate health anonymous from outside (restricted) | Minimal anonymous output | DB down → readiness fails | Automated |

---

## 20. Security Testing

| # | Area | Tests | Requirement | When |
| -: | --- | --- | --- | --- |
| 1 | Authentication | Wrong credentials give a generic message; lockout and unlock; inactive/locked accounts cannot sign in; tokens contain no sensitive data | SRS-AUTH-001/007/008 | S1 D2/D6 |
| 2 | Token behaviour | Tampered signature, `alg=none`, expired access token, expired refresh, refresh reuse revokes chain, logout revokes, deactivation/role change invalidates | SRS-AUTH-004/005, SRS-AUTH-010 | S1 D3/D6; D22 |
| 3 | Authorization matrix | For all 205 endpoints × 7 roles: expected 200/403 from the permission seed; (TBD) cells verified as **deny** | SRS-AUTHZ-001/002/007 | Grows each sprint; full D22 |
| 4 | Data scope | Employee sees only own tasks/timesheets; Manager only own assignments/team; Sales own leads; out-of-scope returns 404; list endpoints never leak out-of-scope rows (count + content) | SRS-FR-008, SRS-AUTHZ-003/008 | S2 D12; D22 |
| 5 | Sensitive operations | Post entry, record payment, cancel invoice, change permissions, change contract status, request AI analysis: require explicit permission **and** produce audit record | SRS-AUTHZ-009 | S3 D17/D18; D22 |
| 6 | Financial data protection | Non-finance roles cannot read invoices/payments/ledger; Management is view-only; backend-controlled fields in requests rejected (400) | SRS-AUTHZ-005, SRS-INT-002 | S3; D22 |
| 7 | Documents | Access follows parent entity; path traversal; type/size validation; deleted docs unreachable | SRS-DOC-003/004 | S2 D11/D12 |
| 8 | Audit integrity | Append-only (update/delete rejected); no passwords/tokens in values; audit failure aborts operation | SRS-AUD-004/005/007 | S1 D5; D22 |
| 9 | Input/injection | SQL injection strings in filters/search (whitelisted fields only); oversize bodies; malformed JSON; unknown fields | SRS-API-005, SRS-NFR-001 | S1 D6; D22 |
| 10 | Rate limiting / headers | Auth rate limit triggers 429; security headers and CORS from config | SRS-NFR-002, SRS-API-014 | S1 D6; D24 |
| 11 | SignalR | Unauthenticated rejected; user isolation; notification content limited to recipient's authorization | SRS-RT-002/003, SRS-NFR-014 | S4 D19; D22 |
| 12 | AI security | Prompt injection in `question`; cross-scope data requests; AI cannot write; no sensitive data beyond minimum in context; provider failure shows no fabricated numbers | SRS-AI-002/005/007/008/009 | S4 D21; D22 |
| 13 | Secrets & logging | No secrets in repo or logs; no full financial payloads/PII in logs | SRS-NFR-001/012 | D22 |
| 14 | Optional | OWASP ZAP baseline scan against the QA environment | SRS-NFR-001 | D22 (Could) |

---

## 21. Financial Testing

**Principle:** every rule below is tested at **unit level on the Domain**, at **integration level through the real pipeline**, and checked again by the **reconciliation run** (D23). Money is asserted with exact `decimal` equality.

### 21.1 Invoice calculations (BRU-02)
| Case | Expected |
| --- | --- |
| 1 line, no tax, no discount | Total = Subtotal |
| Several lines with fractional prices/quantities | Subtotal = Σ line amounts under `IRoundingPolicy` |
| Tax only; discount only; both | `Total = Subtotal + Tax − Discount` |
| Discount > Subtotal + Tax | Rejected (SRS-INV-005) |
| Zero-price line / zero-value invoice | Behaviour defined and tested; Total ≥ 0 |
| Client sends `total`/`subtotal` | 400 (backend controlled) |
| Edit lines after issue | Rejected (BRP-07) |

### 21.2 Payments, allocation and remaining balance (BRU-03)
| Case | Expected |
| --- | --- |
| Partial payment | Status PartiallyPaid; Remaining = Total − Σ valid payments |
| Exact remaining payment | Status Paid; Remaining = 0 |
| Payment > remaining | Rejected (A-15, BRP-06) |
| Payment on Draft/Cancelled | Rejected (SRS-PAY-008) |
| Reverse a payment | Counter-record; Remaining restored; status recomputed; reversal journal posted |
| Cancel invoice with payments | Blocked unless payments reversed (A-16) |
| Overdue | Issued/PartiallyPaid, remaining > 0, due date passed → Overdue; **due today is not overdue** (BRP-08) |
| Multiple payments | Allocation sum never exceeds total; order does not change the result |

### 21.3 Journal entries (BRU-01) and debit/credit rules
| Case | Expected |
| --- | --- |
| Σdebit = Σcredit | Postable |
| Unbalanced | 422 at post; draft may exist |
| Line with both debit and credit, or neither | Rejected |
| Fewer than 2 lines | Rejected |
| Post inactive account | Rejected |
| Edit/delete posted | 409 (SRS-JE-003) |
| Reverse | Counter-entry; net effect zero on every account; original Reversed |
| Auto entries (issue, payment, expense) | Balanced, reference source (SRS-ACC-009), created in the same transaction |

### 21.4 Ledger, balances, trial balance, reconciliation
| Check | Expected |
| --- | --- |
| Ledger shows only Posted lines | Drafts excluded |
| Account balance as-of date | Equals Σ posted movements up to date, respecting the account's normal side |
| Trial balance | Σdebit = Σcredit for every date; mismatch flag never set in valid data (SRS-INT-004) |
| Reports vs ledger | Revenue, expense, P&L equal ledger movements (BRU-04) |
| Reconciliation | Σ open invoice balances = AR ledger balance; difference 0; deliberately corrupted data is detected |
| Traceability | Every journal entry from a business operation links to its source; every invoice/payment links to its entry (BRU-06, SRS-INT-005) |

### 21.5 Idempotency (SRS-API-009)
Required on: **create invoice, record payment, post journal entry, reverse payment** (API/Architecture §13) and recommended on issue/cancel/credit/reverse entry. For each: same key + same body → identical stored response + `Idempotent-Replayed: true` and **no second effect**; same key + different body → 409 `IDEMPOTENCY_KEY_REUSED`; request in progress → 409 + `Retry-After`; missing key → 400; failed (4xx) attempt is not stored as replayable; key scoped per user + operation.

### 21.6 Concurrency (SRS-API-010, SRS-PAY-009)
| Scenario | Expected |
| --- | --- |
| Two clients update the same invoice with the same `version` | One succeeds, one 409 |
| 20 parallel payments whose sum exceeds the balance | Never over-collects; Remaining ≥ 0; exactly the accepted payments are persisted |
| Two parallel `post` of the same entry | One posts, other 422/409; ledger has the lines once |
| Task/contract stale version | 409 |

### 21.7 Atomicity and failure isolation (SRS-INT-001/007, SRS-ERR-003)
- Fault injection after the payment insert but before commit ⇒ no payment, no balance change, no journal, no audit, no outbox row.
- Notification handler throws after commit ⇒ payment remains committed, retried from outbox.
- AI provider down ⇒ financial data untouched.

### 21.8 Financial Definition of Done (added to the project DoD for Sprint 3 code)
Rules covered by unit tests · journal impact verified · idempotency/concurrency tests present where required · audit record verified · reconciliation still zero after the feature's scenario · reviewed by two people.

---

## 22. Integration & E2E Testing

### 22.1 Integration test inventory
| Area | Scenario |
| --- | --- |
| Pipeline | Permission → validation → transaction → audit → outbox in one commit; audit failure rolls back |
| Identity | Role change invalidates tokens and permission cache |
| Operations | Contract status change blocks new assignments; task completion updates progress |
| Billing/Accounting | Issue/payment/expense create balanced entries in the same transaction |
| Events | Outbox → dispatcher → handlers → notification persisted → SignalR push; handler failure isolated |
| Jobs | Submit → worker → result; auth context re-evaluated |
| AI | Authorized scoped request → context from reports → validator → result |

### 22.2 E2E master scenario (executed D12 slice 1, D18 slice 2, D22 and D24 full)
```text
 1. Admin creates roles/users; HR creates department + employees (Sales, Manager, Employee, Finance)
 2. Sales: Lead → Contact → Qualify → Opportunity → Won
 3. Sales: Convert → Client → Draft Contract + Contracted Services → Activate
 4. Management: Create Assignment → assign Manager
 5. Manager: Create Tasks → assign Employee
 6. Employee: Task In Progress → upload Document → record Timesheet → Task Completed
 7. Manager: Complete Assignment (billable-ready flag)
 8. Finance: Create Invoice (lines, tax, discount) → Issue → journal entry exists
 9. Finance: Record partial payment → PartiallyPaid → record remaining → Paid
10. Finance: Record Expense → journal entry exists
11. Verify: Ledger, Account balances, Trial balance balanced, Reconciliation difference = 0
12. Management: Reports (revenue, expense, P&L, AR) equal ledger; Dashboard equals reports
13. Management: Request AI financial analysis → job → result with facts + commentary, every number present in the facts
14. Verify: Notifications received over SignalR for tasks/invoice/payment/job completion
15. Verify: Audit log contains every sensitive step with user, time, old/new values
```
**Negative path variants** (one each): payment over balance → rejected; Employee tries to read invoices → 403; Sales tries to post a journal entry → 403; replayed payment key → no duplicate; unbalanced entry → 422; AI asked for data outside the user's scope → 403.

### 22.3 Regression policy
| When | What runs |
| --- | --- |
| Every PR | Unit + architecture + fast integration subset |
| Each gate (D6, D12, D18) | Full automated suite of all completed sprints + manual smoke of Must flows |
| D22–D24 | Full suite after every batch of fixes; D24 final run on clean deployment |

---

## 23. Requirements Traceability Matrix

All IDs are taken from the SRS, BRD, Database spec and API spec. Priorities follow the SRS (Must/Should/Could/Won't). "Status" is the plan status at the start of the project: **Planned**, **Planned (assumption A-xx)** where a TBD default is used, **Deferred**, or **Not built**.

| Requirement | Module | Sprint | Backend Task | API | Test Type | Status |
| --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-001 Create user account | Authorization | S1 D3 | `CreateUser`, employee link, unique login | E006 | Unit, API, authz | Planned |
| SRS-FR-002, SRS-AUTH-001/002/004/008 Sign in, rotating refresh, generic error | Authentication | S1 D2 | Login, JWT, refresh rotation | E001, E002 | Unit, integration, security | Planned (A-05) |
| SRS-FR-003, SRS-AUTH-005 Sign out / invalidate | Authentication | S1 D2 | Revoke refresh token | E003 | Integration, security | Planned |
| SRS-AUTH-006/007 Password policy, statuses | Authentication | S1 D2 | Identity options, lockout; reset not built | E005 | Unit, security | Planned (A-06); reset Not built |
| SRS-AUTH-009 Security events audited | Authentication/Audit | S1 D5 | Audit retro-fit | E189 | Integration | Planned |
| SRS-AUTH-010/011 Claims; hub token | Authentication | S1 D2; S4 D19 | JWT claims; hub auth | E004; hub | Security | Planned |
| SRS-FR-004 Deactivate account (last Admin) | Authorization | S1 D3 | Deactivate + token revocation | E009, E010 | Unit, integration | Planned |
| SRS-FR-005 Assign role | Authorization | S1 D3 | Assign/remove role | E011–E013 | API, integration | Planned (A-04) |
| SRS-FR-006 Manage permissions | Authorization | S1 D3 | Role–permission replace | E014–E020 | API, authz | Planned (A-02) |
| SRS-FR-007, SRS-AUTHZ-001/002/007/008 Authorization on every operation | Cross-cutting | S1 D2–D3 | `AuthorizationBehavior`, evaluator | all | Authz matrix (all endpoints) | Planned |
| SRS-FR-008, SRS-AUTHZ-003 Data scope | Cross-cutting | S1 D4; S2 | `IDataScopeResolver` per module | all lists | Security, API | Planned (A-03) |
| SRS-AUTHZ-009/010 Sensitive operations; role-change audit + notify | Cross-cutting | S1 D3; S3; S4 D19 | Explicit permissions + audit; N-15 | E158, E130, E126, E020, E071–E075, E195 | Security | Planned |
| SRS-FR-009 Manage departments | Organization | S1 D4 | Department aggregate | E021–E026 | Unit, API | Planned (A-37) |
| SRS-FR-010/011, SRS-ORG-001…008 Employees, status | Organization | S1 D4 (E033 S2 D10) | Employee aggregate, rules | E027–E033 | Unit, integration, API | Planned |
| SRS-FR-012/013 Lead create, status | CRM | S2 D7 | Lead state machine | E034–E040 | Unit, API | Planned; E041 Deferred (A-35) |
| SRS-FR-014/015 Opportunity create, stages | CRM | S2 D8 | Opportunity rules (BRP-02) | E042–E048 | Unit, API | Planned |
| SRS-FR-016, SRS-CRM-002 Convert opportunity to client | CRM | S2 D8 | Convert + client-matches | E049, E050 | Integration, E2E | Planned |
| SRS-FR-017/019, SRS-CRM-005, BRP-05 Client management and protection | Clients | S2 D7 | Client aggregate, delete guard | E051–E057 | Unit, integration | Planned (A-35) |
| SRS-FR-018 CRM activity | CRM | S2 D7 | Activity record/history | E058–E060 | API | Planned |
| SRS-FR-020/022/024, SRS-CRM-003/004/006 Contract create, lifecycle, change audit | Contracts | S2 D8 | Contract aggregate, history | E067–E076 | Unit, concurrency, API | Planned |
| SRS-FR-021, SRS-CRM-007 Contracted services | Contracts | S2 D9 | ContractService | E077–E082 | Unit, API | Planned (billing basis nullable, OQ-12) |
| SRS-FR-023 Service catalog | Services | S1 D5 | Service CRUD | E061–E066 | API | Planned |
| SRS-FR-025/026, SRS-OPS-001/002/011, BRP-03 Assignment | Operations | S2 D9 | Assignment aggregate | E083–E090 | Unit, integration | Planned (A-36) |
| SRS-FR-027/028/029, SRS-OPS-003/004/008, BRP-04 Tasks | Operations | S2 D10 | Task aggregate, history | E092–E098 | Unit, concurrency, security | Planned |
| SRS-FR-030, SRS-OPS-006 Workload | Operations | S2 D10 | Workload query | E099 | API | Planned |
| SRS-FR-031, SRS-OPS-007 Progress | Operations | S2 D10 | `ProgressCalculator` | E091 | Unit | Planned (A-36) |
| SRS-FR-032, SRS-OPS-010 Complete assignment | Operations | S2 D10 | Complete + billable-ready flag | E090 | Integration | Planned (A-17) |
| SRS-OPS-005 Deadline warnings | Operations | S2 D10; S4 D19 | Deadline-approaching event/notification | n/a | Unit | Planned (A-36) |
| SRS-FR-033/034, SRS-DOC-001…007 Documents | Documents | S2 D11 | Document, link, storage port | E101–E108 | Integration, security | Planned (A-09); versioning (SRS-DOC-005) Not built |
| SRS-FR-035/036, BRP-09 Timesheets | Timesheets | S2 D11 | Timesheet entry, review | E109–E115 | Unit, API | Planned (A-11); review Could |
| SRS-FR-037/038, SRS-INV-001…005, BRU-02 Invoice create, total | Invoicing | S3 D15 | `InvoiceCalculator` | E116–E124 | Unit (matrix), API | Planned (A-12) |
| SRS-FR-039/040, SRS-INV-006/007, BRP-07/08 Issue, status | Invoicing | S3 D16 | Issue + journal in same transaction | E125, E128 | Integration, financial | Planned (A-13) |
| SRS-FR-041 Cancel / credit | Invoicing | S3 D16 | Cancel (+ credit) | E126, E127 | Unit, integration | Planned (A-16) |
| SRS-FR-042/043, SRS-PAY-001…009, BRU-03, BRP-06 Payments, remaining balance | Payments | S3 D16 | `RecordPayment` atomic | E130–E133, E128 | Financial, concurrency, idempotency | Planned (A-15) |
| SRS-FR-045, SRS-PAY-003 Reverse payment | Payments | S3 D16 | Reversal + accounting reversal | E134 | Financial | Planned |
| SRS-FR-044, BRP-08 Overdue detection | Invoicing/Jobs | S3 D17; S4 D20 | Overdue service + scheduled job | n/a (visible via E116) | Unit, integration | Planned |
| SRS-FR-046…050, SRS-EXP-001…006 Expenses | Expenses | S3 D17 | Expense, category, journal entry | E135–E145 | Unit, integration | Planned (A-13, A-20) |
| SRS-FR-051, SRS-ACC-002 Chart of accounts | Accounting | S3 D13 | Account aggregate | E146–E151 | Unit, API | Planned |
| SRS-FR-052/053, SRS-JE-001, BRU-01 Journal entry, balance | Accounting | S3 D13 | Entry + lines + validation | E152–E157, E160–E163 | Unit, property (optional) | Planned |
| SRS-FR-054, SRS-JE-004/005/006/008 Post | Accounting | S3 D14 | Atomic post | E158 | Integration, concurrency, idempotency | Planned (A-19) |
| SRS-FR-055, SRS-JE-002/003, BRP-01 Posted protection, reversal | Accounting | S3 D14 | Immutability + reversal | E159 | Unit, integration | Planned (A-14) |
| SRS-FR-056/057/058, SRS-ACC-005/006/007, SRS-INT-004 Ledger, balances, trial balance | Accounting | S3 D14 | Queries over posted lines | E165–E168 | Financial | Planned |
| SRS-FR-059, SRS-ACC-009, SRS-INT-005, BRU-06 Source traceability | Accounting | S3 D14/D16 | Source reference + drill-down | E164, E129 | Integration | Planned |
| SRS-ACC-001/010, BRU-04 Accounting as single source of truth | Accounting/Reporting | S3–S4 | All reports read posted ledger | E170–E178 | Financial (reports = ledger) | Planned |
| SRS-ACC-008, BRP-11 Fiscal periods | Accounting | n/a | `FiscalPeriod` not built | n/a | n/a | Not built (A-18) |
| SRS-INT-001/002/003/005/007, SRS-ERR-003, BRU-05 Financial integrity | Cross-cutting | S3 D13–D18 | Transaction, atomicity, reconciliation | E169 | Financial, fault injection | Planned |
| SRS-INT-006, SRS-API-010 Concurrency | Cross-cutting | S1 D4; S3 D13 | rowversion + 409 | all versioned | Concurrency | Planned (A-07) |
| SRS-API-009, SRS-PAY-006 Idempotency | Cross-cutting | S3 D13 | `IdempotencyBehavior` | E117, E130, E134, E158, E159 | Idempotency | Planned (A-08) |
| SRS-FR-060…063, SRS-FR-066, SRS-FR-067 Revenue, expense, P&L, AR, trial-balance report, financial KPIs | Reporting | S4 D19–D20 | Report services | E170–E173, E176, E177 | Financial, API | Planned (A-28) |
| SRS-FR-065, SRS-FR-068 Cash flow, operational KPIs | Reporting | S4 D20 | Report services | E175, E178 | API | Planned (A-28) |
| SRS-FR-064 Accounts Payable | Reporting | n/a | None (OQ-15) | E174 | n/a | **Deferred** |
| SRS-FR-069, SRS-FR-070 Dashboards, performance | Dashboards/Operations | S4 D20; S2 D10 | Composition services | E180–E183, E100 | API, consistency | Planned; performance Could |
| SRS-FR-071 Financial analysis | AI | S4 D21 | Orchestration + validator | E195 | Unit, integration, security | Planned (A-22/23) |
| SRS-FR-072/073/074 Anomaly, forecast, summary | AI | S4 D21 | Detector, forecast, summarizer | E196–E198 | Unit, integration | Planned (A-25/26) |
| SRS-FR-075, SRS-AI-002/005/007/008 AI authorization and data scope | AI | S4 D21 | Scoped context, delimited input | E195–E201 | Security | Planned |
| SRS-FR-076, SRS-AI-001/003/004/006/009, BRU-08/09/10 AI numeric integrity, read-only | AI | S4 D21 | Backend facts block, validator | E195–E201 | Unit, security | Planned |
| SRS-AI-010 AI request audit | AI/Audit | S4 D21 | `AIRequest` | E199 | Integration | Planned (A-24) |
| SRS-FR-077, SRS-RT-001…009 Real-time delivery | SignalR | S4 D19 | Hub, publisher, reconnect | hub | SignalR integration | Planned |
| SRS-FR-078, SRS-RT-006/010 Notification persistence | Notifications | S4 D19 | Notification + UserNotification | E184–E188 | Integration, API | Planned |
| SRS-FR-079 Notification preferences | Notifications | n/a | Not built | n/a | n/a | Not built (A-32) |
| SRS-FR-080, SRS-CQRS-001…005 Event handling, CQRS | Cross-cutting | S1 D5; S4 D19 | Outbox collection → dispatcher | n/a | Integration | Planned |
| SRS-FR-081, SRS-AUD-001…005/007 Audit recording | Audit | S1 D5 | `AuditBehavior` | n/a | Integration | Planned |
| SRS-FR-082, SRS-AUD-006 Audit review | Audit | S1 D5 | Search/detail | E189, E190 | API, security | Planned (A-33) |
| SRS-FR-083, SRS-BG-001…006 Background processing | Background | S4 D20 | Worker, jobs, scheduler | E191–E194 | Integration | Planned (A-21) |
| SRS-FR-084, SRS-RT-013 Dashboard live refresh | SignalR | S4 D20 | `DashboardRefreshRequested` | hub | Integration | Planned (Could) |
| SRS-FR-085, SRS-RT-014 Internal chat | n/a | n/a | n/a | n/a | n/a | **Won't (this release)** |
| SRS-ERR-001/002, SRS-API-003 Error structure, validation | Cross-cutting | S1 D1 | Exception middleware, validators | all | API (negative) | Planned |
| SRS-API-001/002/004/005/006/007/011 REST conventions, pagination, bearer, formats | Cross-cutting | S1 D1/D4 | Envelope, paging, whitelist | all lists | API | Planned |
| SRS-API-008/013/014 Versioning, OpenAPI, CORS/headers/rate limit | Cross-cutting | S1 D5; S4 D24 | `/api/v1`, OpenAPI, config | E205 | Security | Planned (A-10, A-38) |
| SRS-NFR-001/002 Security basics | Cross-cutting | S1; S4 D24 | HTTPS, secrets, rate limit | n/a | Security | Planned |
| SRS-NFR-003/006 Performance/availability targets | Cross-cutting | S4 D23 | Baseline measurement only | n/a | Performance sanity | **TBD** (no SLA); baseline only |
| SRS-NFR-007 Maintainability, architecture tests | Cross-cutting | S1 D1 | Layer rules | n/a | Architecture | Planned |
| SRS-NFR-009/010 Data integrity, financial accuracy | Cross-cutting | S3 | Constraints, `decimal`, reconciliation | E169 | Financial | Planned |
| SRS-NFR-011/012 Observability, logging, correlation id | Cross-cutting | S1 D1; S4 | Serilog, health checks, correlation | E202–E204 | Integration | Planned |
| SRS-NFR-014/015 Confidentiality, UTC | Cross-cutting | S1; S4 | Scope across API/hub/AI/docs; `IClock` | n/a | Security | Planned |
| SRS-NFR-016 Localization | n/a | n/a | n/a | n/a | n/a | Not built (A-34) |
| BRU-07 Authorized data access | Cross-cutting | S1–S4 | Permission + scope | all | Security | Planned |
| BRU-11 Auditable financial operations | Cross-cutting | S3 | Audit in same transaction | E189 | Integration | Planned |
| BRU-12 Business flow | Cross-cutting | S2–S4 | Lifecycle | n/a | E2E | Planned |
| BRP-02/03/04/05/06/07/08/09/10 | Various | S2–S3 | See rows above | n/a | Unit | Planned; BRP-10 (approval threshold) Not built (A-20) |
| DB-P-01…07 Database principles | Database | S1–S3 | Conventions, constraints | n/a | Integration | Planned |

---

## 24. Dependency Map

### 24.1 Main chain
```text
Foundation (pipeline, errors, logging, CI)
   │ HARD
   ▼
Authentication ──HARD──► Authorization (permissions, scope) ──HARD──► Audit infra + Outbox
   │ HARD                                         │
   ▼                                              │ SOFT
Organization (Employees) ◄───────────────────────┘
   │ HARD (owner/assignee/manager are employees/users)
   ▼
CRM: Lead ─HARD─► Opportunity ─HARD─► Client
                                         │ HARD
Service catalog ───────HARD────────────► Contract ─HARD─► Contracted Service
                                                              │ HARD (Active contract only, BRP-03)
                                                              ▼
                                              Assignment ─HARD─► Task ─┬─HARD─► Timesheet
                                                                       └─SOFT─► Document (parent: task/assignment/contract/client/expense)
                                                                                         
Accounting core (CoA → Journal → Post → Ledger → Balances → Trial balance)
   │ HARD (journal entry must exist in the same transaction)
   ├──► Invoice ─HARD─► Payment
   │       └─ SOFT: links to Client/Contract/ContractedService (optional)
   └──► Expense (SOFT: receipt via Documents)
                │ HARD
                ▼
        Reconciliation ─► Reports ─HARD─► Dashboards
                                   │ HARD
Outbox dispatcher ─HARD─► Notifications ─HARD─► SignalR
Background jobs (HARD for async AI) ─► AI (HARD: Reports/KPIs as trusted data, AuthZ scope, Audit)
```

### 24.2 Dependency table
| Item | Depends on | Type | Why |
| --- | --- | --- | --- |
| Authorization | Authentication | Hard | Permissions evaluated for an authenticated user |
| Every business module | Authorization + pipeline + audit | Hard | SRS-AUTHZ-007, SRS-AUD-004 |
| Users | Employees | Soft (S1) | One account per employee; link added when Organization lands |
| Contracts | Client + Service catalog | Hard | SRS-FR-020/021 |
| Assignment | Active contracted service | Hard | BRP-03, SRS-OPS-011 |
| Task | Assignment + Active employee | Hard | BRP-04, SRS-FR-011 |
| Timesheet | Task assigned to user | Hard | SRS-FR-035 |
| Document | Parent entity authorization | Hard per parent | SRS-DOC-003 |
| Invoice issue / Payment / Expense posting | Accounting engine + `IAccountingPolicy` | Hard | Same-transaction journal (SRS-PAY-004) |
| Payment | Issued invoice | Hard | SRS-PAY-008 |
| Reconciliation | Invoices, payments, ledger | Hard | Arch §12.5 |
| Reports | Posted ledger | Hard | BRU-04 |
| Dashboards | Reports + KPI services | Hard | No independent numbers |
| Notifications / SignalR | Outbox dispatcher + events from S2/S3 | Hard | Arch §16–18 |
| AI | Reports/KPIs, Jobs, AuthZ scope, Audit, `IAiProvider` | Hard | SRS-AI-001/002/009 |
| Anomaly detection | Expenses | Hard | SRS-FR-072 |
| Invoice ↔ Assignment completion | `AssignmentCompleted` flag only | Soft | Billing trigger TBD (A-17) |
| Overdue job | Invoices + scheduler | Hard (scheduler S4 D20) | SRS-FR-044 |

### 24.3 Parallelizable work
| Parallel pair | Sprint |
| --- | --- |
| Organization ∥ Service catalog ∥ Audit infra | S1 D4–D5 |
| Leads/Clients ∥ Service-linked contract design | S2 D7 |
| Documents ∥ Timesheets | S2 D11 |
| Invoices (BE1) ∥ Expense domain preparation (BE2) | S3 D15–D16 |
| Reports ∥ Notifications/SignalR | S4 D19 |
| Dashboards ∥ Background jobs | S4 D20 |
| **QA test design/automation for the next day's feature** ∥ development | Every day |
| Optional acceleration: a spare developer starts the Accounting domain (entity + invariants only) at the end of S2 if S2 closes early | S2 D12 |

---

## 25. Team Responsibility Matrix

Roles only (headcount is an assumption, A-01): **Technical Lead (TL)**, **Backend Dev 1 (BE1)**, **Backend Dev 2 (BE2)**, **QA Engineer 1 (QA1: automation/API)**, **QA Engineer 2 (QA2: manual/security/financial)**. If the team is smaller, merge roles and apply the scope-cut ladder (§7.3).

### 25.1 Backend
| Sprint | TL: main owner areas | BE1: main owner areas | BE2: main owner areas | Integration responsibilities |
| --- | --- | --- | --- | --- |
| S1 | Solution, CI, pipeline design, architecture tests, outbox, health/OpenAPI, code review | Authentication, Authorization, audit, data-scope/pagination conventions | Pipeline behaviors, Users/Roles endpoints, Organization, Service catalog | TL merges; weekly demo |
| S2 | Contract→Assignment event reactions, review, E2E #1 | CRM (Leads, Opportunities), Assignments, Tasks, Timesheets | Clients, Contracts, Contracted services, Progress/Workload, Documents | TL + BE2 on contract/assignment seam (D9) |
| S3 | Decision on A-13, review of all money code, reconciliation oversight | Accounting engine, Invoices (issue/cancel/credit), Reconciliation, Overdue | Idempotency + concurrency infra, Payments, Expenses | BE1 + BE2 on invoice↔payment↔journal seam (D16) |
| S4 | Outbox dispatcher, Notifications, SignalR, Jobs oversight, freeze enforcement | Reports, background infra, AI core, AI validator | KPIs, Dashboards, Forecast, Anomaly, Summary | TL + BE1 on jobs↔AI seam (D20–D21); all: bug fixing D22–D24 |

### 25.2 QA / Testing
| Sprint | Test planning | Test cases | Manual API | Automated | Regression | Bug verification | Security | Integration |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | QA2 test plan v1, templates | QA2 auth/authz/org cases | QA2 Postman exploratory | QA1 test infra, authz harness, auth/org API tests | QA1 at gate | QA2 | QA2 + TL (token tests) | QA1 pipeline/audit atomicity |
| S2 | QA2 S2 plan from state machines | QA2 workflow cases per module | QA2 each module the day after delivery | QA1 API + state-machine suites, E2E #1 | QA1 S1 suite at gate | QA2 | QA2 scope matrix | QA1 conversion/guard scenarios |
| S3 | QA2 financial test design (before D13) | QA2 calc matrix, reversal, reconciliation cases | QA2 Postman financial flows + manual calc cross-check | QA1 financial suite, idempotency, concurrency, E2E #2 | QA1 S1+S2 suites | QA2 (priority) | QA2 money-endpoint matrix | QA1 atomicity/fault injection |
| S4 | QA2 final test plan, release checklist | QA2 AI/SignalR/report cases | QA2 SignalR client + AI real-provider checks | QA1 report/job/AI/SignalR suites | QA1 full regression D22–D24 | QA2 | QA2 + TL full security suite | QA1 master E2E |

**Every day:** developers do code review within the same working day; PRs need 1 approval (2 for money code, Sprint 3).

---

## 26. Bug Management Workflow

### 26.1 States
```text
New → Triaged → In Progress → Fixed → Ready for Retest → Retested → Closed
                     ▲                                       │
                     └────────── Reopened (retest failed) ◄──┘
```
| State | Owner | Exit condition |
| --- | --- | --- |
| New | Reporter (QA/dev) | Complete bug record (see 26.3) |
| Triaged | TL + QA lead | Severity, priority, owner, sprint set (daily, 15 min) |
| In Progress | Developer | Fix started on a branch linked to the bug |
| Fixed | Developer | PR merged with a regression test |
| Ready for Retest | Developer | Deployed to QA environment |
| Retested | QA | Verified on the build; regression subset run |
| Closed | QA | Verified fixed, no new defects; or "won't fix / duplicate" with reason |

### 26.2 Severity and priority
| Severity | Definition | Examples |
| --- | --- | --- |
| **Sev-1 Critical** | Money, security or data integrity wrong, or system unusable | Trial balance unbalanced; payment over-collects; role bypass; data leak across scope; migration fails |
| **Sev-2 Major** | Core Must flow broken, no workaround | Cannot issue invoice; assignment on suspended contract allowed; token refresh broken |
| **Sev-3 Minor** | Feature wrong with workaround; wrong error code/message | 400 instead of 422; wrong filter result |
| **Sev-4 Trivial** | Cosmetic, docs, naming | Typo in OpenAPI description |

| Priority | Meaning | Target |
| --- | --- | --- |
| P1 | Fix before any further merge | Same working day |
| P2 | Fix this sprint | Next working day |
| P3 | Fix before release | Before D22 |
| P4 | Backlog | Known gap |

### 26.3 Required bug fields
ID · title · **severity** · **priority** · **regression flag** (Y/N: did it work before?) · **environment** (local/CI/QA, build/commit) · module and endpoint ID · requirement ID · **reproduction steps** · **expected result** · **actual result** · request/response samples (tokens redacted) · attachments/logs with `correlationId` · reporter · owner · found in sprint/day · fixed in build · retest result.

### 26.4 What blocks a sprint
- Any open **Sev-1** or **Sev-2** → sprint cannot close.
- Any open **Sev-3** on a Must flow, or Sev-3 count above 5 per sprint → needs TL approval with a dated fix plan.
- Any failing automated test in the regression suite → blocks the gate (fix or documented exclusion approved by TL).
- Any bug with **regression = Y** on money, security or authorization → treated as at least Sev-2.
- Sprint 3 only: any financial-suite failure is Sev-1 until proven test error.

---

## 27. Definition of Done

### 27.1 Feature DoD (project-wide)
A feature is **Done** only when all of the following are true:

1. Requirement IDs understood and linked (SRS/BRD), TBDs mapped to a registered assumption (A-xx).
2. **Database** implemented: entities, constraints, indexes, migration applied on clean DB and upgrade path.
3. **Business rules** implemented in the Domain (state machines, calculations) with domain exceptions.
4. **API** implemented per API spec: route, verb, DTOs, status codes, error envelope, pagination/filter/sort where listed.
5. **Validation** implemented (FluentValidation + domain + DB constraints).
6. **Authorization** implemented: permission + data scope; (TBD) cells deny by default; row exists in the authz matrix harness.
7. **Error handling**: all documented 4xx cases return the uniform error structure; no stack traces leak.
8. **Audit** implemented where required (writes on sensitive and financial entities, security events), in the same transaction.
9. **Domain events** raised where the architecture catalog lists them.
10. **Unit tests** for rules and calculators; **integration tests** for persistence, transaction, events.
11. **API tests**: happy path + validation failure + 401 + 403 + 404 + 409/422 where applicable.
12. **Negative and security cases** tested (including scope).
13. **Idempotency/concurrency** implemented and tested where the API spec requires it.
14. **Code reviewed** (1 reviewer; 2 for money code) and architecture tests green.
15. **Documentation updated**: OpenAPI annotations/examples, Postman request, module README note, assumption register.
16. **No known blocking defects** (Sev-1/Sev-2) for the feature.
17. **Regression passed** at the feature's merge and at the sprint gate.

### 27.2 Sprint DoD
All planned Must items Done · Should items Done or explicitly moved by TL with reason · gate criteria met (§28) · sprint demo given · retrospective actions recorded · Postman collection and OpenAPI updated · release notes list deferred items.

### 27.3 Release DoD
See §30.

---

## 28. Sprint Quality Gates

Targets marked **[Recommendation]** are team-chosen thresholds, because the documents do not define performance/SLA targets (SRS-TBD-14).

### Gate 1 — end of Day 6: Authentication + Authorization + Organization stable
| # | Criterion | Measure |
| -: | --- | --- |
| 1 | Endpoints complete | E001–E033, E061–E066, E189–E190, E202–E205 (45) implemented, all Must items done |
| 2 | Authentication security | All token/lockout/refresh-reuse tests pass |
| 3 | Authorization | Authz matrix harness green for all S1 endpoints; (TBD) cells verified deny; last-admin rule proven |
| 4 | Pipeline | Audit atomicity test and outbox collection test pass; audit append-only proven |
| 5 | Architecture | Architecture tests green in CI |
| 6 | Defects | 0 open Sev-1/Sev-2 |
| 7 | Coverage | ≥ 80% line coverage on S1 Application/Domain **[Recommendation]** |
| 8 | Documentation | OpenAPI served; Postman v1 delivered; seed data script works from empty DB |

### Gate 2 — end of Day 12: CRM → Contract → Operations workflow stable
| # | Criterion | Measure |
| -: | --- | --- |
| 1 | Endpoints complete | 75 of the 76 S2 endpoints (E041 deferred); Must items 100% |
| 2 | State machines | 100% of valid and invalid transitions tested for lead, opportunity, contract, assignment, task, timesheet |
| 3 | E2E #1 | Lead → Opportunity → Client → Contract → Assignment → Task → Timesheet/Document → Completed passes |
| 4 | Business guards | BRP-02/03/04/05 verified: no assignment on non-Active contract; no client delete with history |
| 5 | Scope | Role scope tests pass (A-03) |
| 6 | Events | Every listed transition produces its outbox event |
| 7 | Regression | S1 suite green |
| 8 | Defects | 0 open Sev-1/Sev-2; Sev-3 ≤ 5 |

### Gate 3 — end of Day 18: Billing → Payment → Accounting financially consistent
| # | Criterion | Measure |
| -: | --- | --- |
| 1 | Endpoints complete | E116–E169 implemented; E127 optional |
| 2 | Accounting integrity | Trial balance balanced after every scenario; reconciliation difference = 0 |
| 3 | Invoice/payment math | Calculation matrix 100% pass; BRU-01/02/03 100% covered |
| 4 | Atomicity | Fault-injection test proves no partial state |
| 5 | Idempotency | Replay/mismatch/in-progress/missing-key tests pass on all required endpoints |
| 6 | Concurrency | 20-parallel-payment test and parallel-post test pass |
| 7 | Auditability | Audit record exists for every sensitive financial operation |
| 8 | E2E #2 | Invoice → Payments → Ledger → Trial balance passes |
| 9 | Regression | S1 + S2 suites green |
| 10 | Defects | **0 open Sev-1/Sev-2**; 0 open financial-suite failures |
| 11 | Coverage | ≥ 95% on Accounting/Billing domain **[Recommendation]** |
| 12 | Decisions | A-13, A-14, A-15, A-16 confirmed by supervisor (or recorded as accepted risk) |

### Gate 4 — end of Day 24: Reports → AI → Notifications + full E2E stable (Release Gate)
| # | Criterion | Measure |
| -: | --- | --- |
| 1 | Scope | All Must endpoints implemented; Should items implemented or listed in Known Gaps; E041 and E174 documented as deferred |
| 2 | Feature freeze | No feature merges after D21 |
| 3 | E2E master scenario | All 15 steps + negative variants pass on a clean deployment |
| 4 | Financial reconciliation | Run on E2E dataset + generated data: trial balance balanced, AR reconciles, reports = ledger |
| 5 | Security suite | Authz matrix 205 endpoints green; scope, token, AI security tests green |
| 6 | AI | Validator rejects numbers outside context; failures never alter financial data; read-only proven |
| 7 | Real-time | SignalR auth/isolation/reconnect tests green |
| 8 | Full regression | 100% green across S1–S4 |
| 9 | Defects | **0 open Sev-1/Sev-2**; Sev-3 each with accepted workaround |
| 10 | Performance sanity | Baselines recorded for 3 scenarios; no query without proper index in the 5 heaviest endpoints |
| 11 | Documentation | OpenAPI, Postman, README/runbook, assumption register, known gaps published |
| 12 | Deployability | Fresh environment deploy from README succeeds; migrations apply; smoke test passes |

---

## 29. Risks & Mitigation

| # | Risk | Likelihood | Impact | Mitigation | Trigger / contingency |
| -: | --- | --- | --- | --- | --- |
| R1 | Many TBDs (39 API, 18 SRS) change requirements mid-project | High | High | Assumption register (§7.4) with isolation interfaces; decision dates; five high-cost assumptions reviewed before D1 | If a decision flips after its "decide by" date: log as change request, schedule on D22–D24 only if Sev-1 |
| R2 | Accounting policy (A-13) wrong | Medium | High | `IAccountingPolicy` + tests through the policy; supervisor review D13 | Re-map accounts via seed/policy; no schema change |
| R3 | Sprint 2 volume (76 endpoints) | High | Medium | Templates from S1; state-machine helper; Could items last; TL pairing | Cut ladder: E100, E114–E115, then Should items without dependants |
| R4 | Financial bugs (rounding, over-payment, imbalance) | Medium | Critical | Domain-level tests first; two-person review; financial suite on every PR in S3; reconciliation as a tripwire | Freeze other work until fixed (Sev-1) |
| R5 | Concurrency/idempotency subtle defects | Medium | High | Built and tested on D13 before dependent code; stress tests D16/D18 | Re-test after any change to invoice/payment handlers |
| R6 | Sprint 4 integration overload (events, SignalR, jobs, AI) | High | High | Outbox collection built in S1; overdue logic in S3; TL owns events/SignalR; feature freeze D21 | Cut: E179, dashboard live refresh, E196/E198, notification extras; AI Must (E195) never cut |
| R7 | AI provider unavailable, costly or non-deterministic | Medium | Medium | Port + fake provider; validator; one gated smoke test | Ship with fake/deterministic provider and document provider config |
| R8 | Test infrastructure instability (Testcontainers/Docker on student machines) | Medium | Medium | LocalDB fallback; CI as reference environment; infra built D1 | Switch fixtures to LocalDB |
| R9 | 3 days/week reduces continuity (context loss, merge conflicts) | High | Medium | Daily written handoff in the PR; short-lived branches (≤ 1 day); trunk-based with feature flags for incomplete slices | Rebase daily; TL resolves conflicts first thing |
| R10 | Team member unavailable | Medium | Medium | Pair on each seam; module template; docs | Re-assign by §25; apply cut ladder |
| R11 | Permission matrix unknown → authz tests churn | High | Medium | Data-driven harness generated from seed | Change seed only |
| R12 | Scope creep (frontend questions, extra reports, chat) | Medium | Medium | Explicit out-of-scope list (§2.2); change requests only through TL | Add to "Future" list |
| R13 | Performance of ledger/trial balance/dashboards (derived data, no stored balances) | Medium | Medium | Indexes per DB §12; seed 10k lines on D18; allowed snapshot only if proven necessary (DB §10) | Add optional `AccountBalance` snapshot job (not planned) |
| R14 | Security gaps found late | Medium | High | Authz harness from S1; security tests every sprint; D22 full suite | Sev-1 until fixed |
| R15 | Documentation drift | Medium | Low | DoD item 15; OpenAPI generated from code | D23 doc review |

---

## 30. Final Release Checklist

**Scope and decisions**
- [ ] All Must endpoints implemented; Should endpoints implemented or listed in **Known Gaps**
- [ ] **Deferred / not built:** E041 (lead reopen), E174 (accounts payable), `FiscalPeriod`, notification preferences, password reset, document versioning, report export, internal chat (Won't)
- [ ] 203 endpoints built (205 − E041 − E174), plus `/hubs/notifications` (adjust if any Could item was also cut)
- [ ] Assumption register (A-01…A-38) reviewed with supervisor; accepted/changed items recorded

**Quality**
- [ ] Full automated regression 100% green on a clean environment
- [ ] E2E master scenario + negative variants pass
- [ ] Authz matrix green for all endpoints; (TBD) cells verified deny
- [ ] Security suite green; no secrets in repository, config samples or logs
- [ ] 0 open Sev-1/Sev-2; remaining bugs documented with workarounds
- [ ] Architecture tests green; code coverage report archived

**Financial**
- [ ] Trial balance balanced; reconciliation difference = 0 on final dataset
- [ ] Reports = ledger; dashboards = reports; AI facts = reports
- [ ] Every journal entry traces to a source; every sensitive operation audited
- [ ] Idempotency and concurrency suites green; fault-injection atomicity test green

**AI, real-time, jobs**
- [ ] AI fake-provider suite green; real-provider smoke test passed or documented
- [ ] AI read-only proof (row-count/state comparison) and prompt-injection tests green
- [ ] SignalR auth/isolation/reconnect green
- [ ] Scheduled jobs (overdue, idempotency purge, outbox sweep) verified

**Operations and handover**
- [ ] Migrations apply from empty DB and from previous version; seed/demo data script works
- [ ] Deployment configuration documented: connection string, JWT keys, token lifetimes, CORS origins, rate limits, file storage path, AI provider settings (all from environment, HTTPS only)
- [ ] Health endpoints verified; OpenAPI available (access restricted outside development)
- [ ] OpenAPI + Postman collection delivered to the frontend team; error/response conventions documented
- [ ] README/runbook, module overview, assumption register, known gaps and release notes published
- [ ] Release tagged (`v1.0-backend`); final demo given; retrospective recorded

---

*End of plan. Recommended import path: Section 13 (calendar) → Jira/Trello cards (one per day per owner); Section 15 (API plan) → epics per endpoint group; Section 23 (traceability) → requirement links; Section 26 → bug template.*