# FINORA — Consistency and Gap Register

| Item | Value |
|---|---|
| Version | 1.0 (Draft) |
| Date | 21 October 2026 |
| Reviewed documents | BRD v1.0, SRS v1.0, Database Requirements v1.0, Module Architecture v1.0, System Architecture v1.0, API Specification v1.0 (205 endpoints + 1 SignalR hub) |
| Purpose | Record every cross-document conflict, gap, and unresolved decision found while building the System Design. **Nothing here was silently repaired.** Each item has a recommendation that still needs approval. |

**Reading guide**
- **Severity:** **Blocker** (stops database, authorization, financial, or API work), **High**, **Medium**, **Low**.
- **Document names:** two files are both labelled "Document 2" (Database Requirements and System Architecture), and the API Specification is "Document 3". This register uses the full titles. Renumbering them is item **CG-31**.
- **Authority rule used:** SRS first, then API Specification, then Database Requirements, then BRD (per your brief). Where the Module Architecture and System Architecture disagree with each other, the item says so.
- **Decision owners** are roles, because no names are given: *Product owner* (the team member who owns scope), *Finance stakeholder* (the person defining accounting policy, or the supervisor acting as one), *Tech lead* (the person who owns the architecture), *Team* (all five developers).

---

## Part A — Inconsistencies between documents

### A1. Architecture documents against each other

| ID | Severity | Issue | Sources | Impact | Recommendation | Approval |
|---|---|---|---|---|---|---|
| CG-01 | Blocker | **Solution structure.** Module Architecture §3 and §27 describe one *Contracts* assembly per module and architecture tests that fail the build on forbidden references. System Architecture §5 describes four projects (API, Application, Domain, Infrastructure) with feature folders and has no per-module assemblies. | Module Arch §1, §27, §28 rule 4; System Arch §1.4, §5 | The team cannot start the solution skeleton until one is chosen. The choice also decides how "modules may only reference Contracts" is enforced. | Use **the four-project solution with one folder/namespace per module** and a public `Abstractions` namespace per module. Enforce boundaries with **architecture tests** (for example NetArchTest) and `internal` visibility. Keep per-module assemblies as an upgrade path. Reason: five students, one deployable, simpler builds. | Tech lead + Team |
| CG-02 | High | **Name clash: "Contracts".** In the Module Architecture "Contracts" means both a *business module* (Contracts & Services) and the *public interface assembly of each module*. System Arch also has a `Domain/Contracts` folder. | Module Arch §2, §27; System Arch §5.1 | Confusing folders such as `Contracts/Contracts`. Code reviews will argue about which is meant. | Rename the public interface layer to **`Abstractions`** (or `PublicApi`). Keep "Contracts" for the business module only. | Tech lead |
| CG-03 | High | **How Accounting reacts to Finance.** Module Arch: Accounting *consumes Finance events* in the same transaction, and Finance has no reference to Accounting. System Arch §12.3 and §16.2: the *handler* builds the journal entry through `IAccountingPolicy` inside the payment transaction, and says after-commit events carry only side effects. | Module Arch §11, §25 WF-D, ADR-009; System Arch §12.3, §16.2 | Two different call paths for the most critical operation. If done wrongly, Finance depends on Accounting or the journal posts after commit. | Adopt **Module Architecture's** model: Finance raises a domain event; the dispatcher publishes it **inside the unit of work before commit**; an Accounting handler creates and posts the entry using the Accounting-owned `IAccountingPolicy`. After-commit events stay for notifications and similar. | Tech lead |
| CG-04 | High | **Invoice and payments aggregate.** Module Arch §26: the Invoice aggregate **owns InvoiceLines and Payments** (recommended). System Arch §7: Invoice owns lines but **payments reference the invoice by id** (separate aggregate). | Module Arch §26; System Arch §7 | Decides where the concurrency token lives and how BRU-03 and the overpayment rule are enforced under concurrency (SRS-PAY-009). | Use **Invoice as aggregate root that owns Payments** (still stored in a separate table). One concurrency token then protects the balance. | Tech lead |
| CG-05 | Medium | **Outbox status.** Module Arch: outbox is optional and needs approval (ADR-010). System Arch §16: outbox is the standard mechanism for all domain events. | Module Arch ADR-010, §34 AQ-13; System Arch §1.4, §15, §16 | Unclear whether to build an outbox table in sprint 1. | Treat outbox as **Recommended, requires approval**. Start with a small outbox for application events (notifications, job enqueue) only. In-transaction handlers do not need it. | Tech lead |
| CG-06 | Medium | **Component list differs from module list.** System Arch §4 lists about 20 components (Clients, Services, Assignments, Tasks, Invoicing, Payments, Authorization and so on). Module Arch defines 12 modules. | System Arch §1.6, §4; Module Arch §2 | Developers may create 20 modules. | Treat the System Arch list as a **component view**. The **12 modules of the Module Architecture are the boundaries**. Map each component to its module in the design. | Tech lead |
| CG-07 | Medium | **Idempotency storage.** DB Requirements put the idempotency key on **Payment**. System Arch §13 uses a separate **IdempotencyRecord** table for all financial commands. API Spec §9 requires keys on five commands, not only payments. | DB §3.9; System Arch §13; API §9 | Payment-only storage cannot protect invoice creation, posting, or reversals. | Use a **generic IdempotencyRecord** table. Remove the key from Payment, or keep it only as an audit reference. Update DB Requirements. | Tech lead |
| CG-08 | Medium | **Notification verb.** Module Arch §9 shows `PATCH notifications/{id}/read`; API Spec E186 uses `POST`. | Module Arch §9; API E186 | Minor, but the frontend will code against one. | **API Specification wins.** Update Module Architecture. | Tech lead |

### A2. API Specification against Module Architecture (provisional endpoints were replaced)

The Module Architecture used *provisional* routes. The attached API Specification is now the baseline, so its names win. Update Module Architecture §9 as follows.

| ID | Severity | Module Architecture (provisional) | API Specification (baseline) | Impact |
|---|---|---|---|---|
| CG-09 | Low | `leads/{id}/opportunities` | `POST /opportunities` with `leadId` (E043) | Route shape only |
| CG-10 | Low | `opportunities/{id}/change-stage`, `/mark-won`, `/mark-lost` | `/stage`, `/win`, `/lose` (E046–E048) | Route names |
| CG-11 | Low | `assignments/{id}/tasks` (create) | `POST /tasks` with `assignmentId` (E093) | Route shape |
| CG-12 | Low | `PUT tasks/{id}/assignee`; `tasks/{id}/status-changes` | `POST /tasks/{id}/assign`; `POST /tasks/{id}/status` (E096–E097) | Verb and name |
| CG-13 | Low | `PUT users/{id}/roles` | `POST /users/{id}/roles`, `DELETE /users/{id}/roles/{roleId}` (E012–E013) | Verb, add/remove model |
| CG-14 | Low | `accounts`, `accounts/{id}/ledger`, `accounts/{id}/balance` | `chart-of-accounts`, `ledger/accounts/{accountId}`, `account-balances` (E146–E167) | Route names |
| CG-15 | Low | `payments/{id}/reversals`; `reports/kpis/financial`; `ai/expense-anomalies`; `documents/{id}/links` | `/reverse`; `reports/financial-kpis`; `ai/anomaly-detection`; `/associations` | Route names |

### A3. API Specification against module boundaries (ownership problems)

| ID | Severity | Issue | Sources | Impact | Recommendation | Approval |
|---|---|---|---|---|---|---|
| CG-16 | High | **E129 `GET /invoices/{id}/journal-entries`** lives under `invoices` but returns Accounting data. Module Arch rule 6 forbids Finance depending on Accounting. | API E129; Module Arch §28 rule 6 | If implemented in Finance, it creates the forbidden Finance → Accounting dependency. | Keep the **URL** but implement it in the **Accounting module** (`GetJournalEntriesBySource`). The Accounting API folder hosts the route. | Tech lead |
| CG-17 | High | **E033 `GET /employees/{id}/open-tasks`** is an Organization route returning Operations data. Operations depends on Organization, not the reverse. | API E033; Module Arch §29 | Creates an Organization → Operations dependency. | Implement it in **Operations** (route under `employees`). Organization never reads tasks. | Tech lead |
| CG-18 | Medium | **E099 `/workload` and E100 `/performance/employees/{id}`** have no module in the API Spec. E100 uses timesheet data. | API §16.3; Module Arch §3.5 | Ownership unclear (Operations or Reporting). | **Operations** owns both (it owns tasks and timesheets). Reporting may reuse them for KPIs. | Team |
| CG-19 | Medium | **E169 `/accounting/reconciliation`** compares Finance invoices with the Accounting ledger. | API E169; Module Arch §15 | Spans two modules. | Implement in **Reporting** (read composition), calling Finance and Accounting query abstractions. | Tech lead |
| CG-20 | Medium | **E076 `/contracts/{id}/history`** is a contract-scoped audit view. | API E076; Module Arch §24 | Contracts would need to read audit data, or Audit would need Contracts permissions. | Serve it from the **Audit module** under the contract route, authorized with `Contracts.ReadHistory`. | Tech lead |
| CG-21 | High | **Dashboards need AI data.** E180 returns `latestAiInsights`; E181 returns `flaggedAnomalies`. Module Arch forbids Reporting → AI (MQ-10 left it TBD). | API E180–E181; Module Arch §9, MQ-10 | Either a forbidden dependency or empty fields. | Return **empty arrays** from Reporting for now and let Angular call AI endpoints (E199–E201) for those widgets. Revisit when AI result persistence is decided. | Product owner + Tech lead |
| CG-22 | Medium | **Duplicate job views.** `/jobs` (E191–E193) and `/ai/jobs` (E199–E201) expose the same store; module ownership of `jobs*` was TBD (MQ-12). | API §28–29; Module Arch §9 | Two ways to fetch the same result. | `jobs*` is a **platform endpoint group** (host project). `ai/jobs*` stays as a filtered view that delegates to it. Do not build two stores. | Team |

### A4. API Specification against Database Requirements

| ID | Severity | Issue | Sources | Impact | Recommendation | Approval |
|---|---|---|---|---|---|---|
| CG-23 | **Blocker** | **Invoice header links.** API E117 requires `contractedServiceId` and `assignmentId` on the invoice. DB Requirements Invoice has only `contract` (optional); services, tasks, and timesheets link through **InvoiceLine**. | API §19, E117; DB §3.8 | The invoice table design depends on this. | Add optional `ContractedServiceId` and `AssignmentId` to Invoice **or** drop them from the API header and use line-level links. Prefer **adding them to Invoice** (matches the API and SRS-INV-001). Update DB Requirements. | Product owner + Tech lead |
| CG-24 | High | **Conditional entities become required.** DB lists TaskStatusHistory, AIResult, and AnomalyFlag as *conditional*. The API requires task status history (E098), retrievable AI results (E193, E201), and anomaly flags on the dashboard (E181). | DB §3.5, §3.15; API E098, E181, E193, E201 | Missing tables at implementation. | Treat **TaskStatusHistory as required**. Treat **job/AI result persistence as required** with retention TBD. Keep AnomalyFlag conditional until the review workflow exists (see CG-21). | Product owner |
| CG-25 | Medium | **Tables not in the DB Requirements.** The architecture needs `IdempotencyRecord`, `OutboxMessage` (if adopted), and a persisted `BackgroundJob` queue. DB lists only BackgroundJob. | System Arch §13, §15, §19; DB §3.15 | Database design omits infrastructure tables. | Add them to the DB Requirements as **technical tables owned by the Platform**. | Tech lead |
| CG-26 | Medium | **Polymorphic links assumed.** API uses `entityType` + `entityId` for documents and CRM activities. DB marks polymorphic vs dedicated links as TBD (DM-OQ-20). Naming also differs: DB `DocumentLink`, System Arch `DocumentAssociation`, API `associations`. | API §14.4, §17; DB §3.3, §3.6, DM-OQ-20; System Arch §22 | Foreign-key integrity differs by choice. | Choose **one `DocumentLink` table with `EntityType` + `EntityId`** and application-level existence checks. Call the API resource "associations" but keep the table `DocumentLink`. | Tech lead |
| CG-27 | Medium | **Accounting identification gaps.** Cash Flow (E175), A/R (E173), and reconciliation (E169) need to know which accounts are cash and receivable. DB lists these flags as TBD. | API E169, E173, E175; DB §7; SRS OQ-11 | Reports cannot be built correctly without a mapping. | Add **account purpose flags or a configuration table** (cash/bank, receivable, revenue, expense). Decide with the Finance stakeholder. | Finance stakeholder |

### A5. Role and requirement inconsistencies

| ID | Severity | Issue | Sources | Impact | Recommendation | Approval |
|---|---|---|---|---|---|---|
| CG-28 | Medium | **Assignment creator.** SRS-FR-025 and OQ-13 leave it TBD (Management/Sales/Manager). API E084 labels Management "(BRD)". E086 (assign manager) is Management per SRS. | SRS-FR-025/026; API E084, E086 | The API overstates certainty. | Mark E084's roles as **candidate, TBD**. | Product owner |
| CG-29 | Medium | **Role creation.** API E015/E017 let Admin create or rename roles. BRD defines exactly seven roles. | API E015; BRD §8 | Risk of inventing roles. | Seed the **seven roles**; keep E015 disabled until approved. | Product owner |
| CG-30 | Low | **Frontend technology.** Your brief says Angular. None of the six documents names a frontend framework. | Brief; all documents | Not a conflict, but the frontend integration section is a new recommendation. | Record Angular as a **team decision**, not a documented requirement. | Team |
| CG-31 | Low | **Document labelling.** Database Requirements and System Architecture are both titled "Document 2". | Document headers | Confusing references. | Renumber: SRS=1, Database=2, Module Arch=3, System Arch=4, API=5. | Team |
| CG-32 | Low | **Team size.** BRD assumption A-10 says "small student team". Your brief says five people. | BRD A-10; brief | None. | Record **five** as the planning assumption. | Team |

---

## Part B — Decisions required, prioritized

**How to read:** *Can proceed?* means whether implementation can start on the affected area while the decision is open.

### B1. Blockers (resolve in the first week)

| ID | Decision | Source | Why it matters | Options | Recommended default | Owner | Can proceed? |
|---|---|---|---|---|---|---|---|
| DR-01 | Solution structure (CG-01/02) | Module Arch, System Arch | Everyone writes code in it | 4 projects + folders / per-module projects | 4 projects + folders + architecture tests | Tech lead | **No** (sprint 1) |
| DR-02 | Money wire format and precision | API §5, SRS-INT-008, SRS-INV-004 | Every financial DTO and column | JSON number / JSON string; `decimal(19,4)` vs `(18,2)` | Store `decimal(19,4)`. Use JSON **strings** for money if the Angular client must avoid floating-point rounding; the API examples show numbers, so confirm before the first financial DTO is coded. | Finance stakeholder + Tech lead | Partly (use `decimal(19,4)`) |
| DR-03 | Currency and tax model | SRS OQ-16 | Invoice schema, reports | Single currency / multi | Single currency, one currency code in config; invoice-level tax amount | Finance stakeholder | Partly |
| DR-04 | Revenue recognition and account mapping (OQ-11) | SRS-INV-012, PAY-007 | What journal entries each event creates | At issue / at payment | Decide with Finance; until then implement the **policy interface** and seed a minimal chart | Finance stakeholder | **No** for Accounting posting |
| DR-05 | Permission catalog and role matrix | SRS §5 | Authorization on every endpoint | Fixed matrix / configurable | Approve the **API Spec's permission names** as v1 defaults, role mapping per BRD cells | Product owner | **No** for authorization tests |
| DR-06 | Data scope per role | SRS-TBD-04 | Query filters on every list | Ownership / department / team | Employee = self; Manager = own assignments/team; Finance, Management = company-wide; Sales = own records (TBD) | Product owner | Partly |
| DR-07 | Invoice header links (CG-23) | API E117, DB §3.8 | Invoice table | See CG-23 | Add both optional links | Tech lead | **No** for Finance schema |
| DR-08 | Posted-entry immutability and reversal (BRP-01, OQ-10) | SRS-JE-003 | Journal behaviour and E159 | Confirm / reject | **Confirm** (standard accounting practice) | Finance stakeholder | Partly |
| DR-09 | Concurrency mechanism | API §10, SRS-TBD-11 | Every update DTO and Angular form | ETag/If-Match / `version` field | **`version` field backed by SQL `rowversion`** | Tech lead | **No** for PUT/POST design |
| DR-10 | Token lifetimes, revocation approach | SRS-TBD-01 | Login/refresh design | Short access + rotating refresh | Access 15 min, refresh 7 days (placeholders, **not approved**) | Tech lead | Yes (configurable) |

### B2. High

| ID | Decision | Source | Recommended default | Owner | Can proceed? |
|---|---|---|---|---|---|
| DR-11 | Overpayment policy | SRS-TBD-07 | Reject | Finance stakeholder | Yes (reject) |
| DR-12 | Approval workflows (contracts, expenses, timesheets) | OQ-02 | None in v1; keep status fields | Product owner | Yes |
| DR-13 | Timesheet applicability | OQ-03 | Optional for all services in v1 | Product owner | Yes |
| DR-14 | Billing basis and billing trigger | OQ-12 | Manual invoice creation by Finance referencing completed work | Product owner | Yes |
| DR-15 | Who creates assignments | OQ-13 | Management | Product owner | Yes |
| DR-16 | Multi-role users | OQ-14 | One role per user | Product owner | Yes |
| DR-17 | AI provider, data sharing, result persistence | OQ-07 | Provider behind `IAiProvider`; persist results with expiry | Team + supervisor | Yes (use a fake provider first) |
| DR-18 | File storage provider and file rules | SRS-TBD-05 | Local file storage adapter in development | Tech lead | Yes |
| DR-19 | Reporting formulas (collection rate, aging buckets, cash-flow method) | SRS §16 | Define in a short Finance-approved list | Finance stakeholder | Partly |
| DR-20 | Audit reviewer roles and retention | OQ-17 | Admin + Finance read; retention TBD | Product owner | Yes |

### B3. Medium and low (see the SRS and API open-decision lists; none block sprint 1)

Notification preferences (OQ-04), Accounts Payable (OQ-15), fiscal periods (OQ-19), password reset (SRS-TBD-02), report export formats, document versioning, rate-limit values, SignalR backplane (single instance first), job library, localization, department hierarchy depth, lead reopen, client duplicate attributes, invoice/entry numbering formats, OpenAPI path.

---

## Part C — Technical risk register

| ID | Risk | Likelihood | Impact | Mitigation | Owner |
|---|---|---|---|---|---|
| RK-01 | Accounting policy undecided; journal posting built on guesses | High | High | Implement Accounting against an `IAccountingPolicy` with a minimal seeded chart; get Finance sign-off before reports | Finance stakeholder |
| RK-02 | Five developers touch shared base classes at once | High | Medium | Freeze shared kernel contracts in sprint 1; one pull-request reviewer rule | Tech lead |
| RK-03 | Module boundaries erode (cross-module table access) | Medium | High | Architecture tests in CI from day one | Tech lead |
| RK-04 | In-transaction accounting failure blocks payments | Medium | Medium | Clear error codes; integration tests for rollback | Finance developer |
| RK-05 | AI numbers diverge from backend facts | Medium | High | Numeric validator tests with a mock provider | AI developer |
| RK-06 | Notification loss on crash | Medium | Medium | Small outbox plus reconnect recovery via E184 | Platform developer |
| RK-07 | Permission matrix delays authorization tests | High | Medium | Approve defaults early (DR-05) | Product owner |
| RK-08 | Scope too large for the timeline | High | High | MoSCoW: build Must Have first; mark Should/Could in the backlog | Product owner |
| RK-09 | Frontend and backend drift on DTOs | Medium | Medium | Generate the Angular client from OpenAPI in CI | Frontend lead |
| RK-10 | Concurrency bugs under parallel payments | Medium | High | Concurrency integration tests (TS-FIN-07) | Finance developer |

---

## Part D — Decisions the team must approve before implementation starts

1. Solution structure and the `Abstractions` naming rule (DR-01).
2. Journal posting mechanism: in-transaction event handler in Accounting (CG-03).
3. Invoice aggregate owns payments (CG-04).
4. Invoice header links (DR-07) and the other schema additions in A4.
5. Concurrency mechanism: `version` field (DR-09).
6. Money representation and precision (DR-02) and currency (DR-03).
7. The API Specification's permission names as v1 defaults (DR-05) and the data-scope defaults (DR-06).
8. Route ownership for E033, E076, E129, E169, and the job endpoints (CG-16 to CG-22).
9. Accounting policy owner and date for DR-04 (needed before the Accounting sprint).
10. Frontend: Angular, and generated clients from OpenAPI (CG-30).
