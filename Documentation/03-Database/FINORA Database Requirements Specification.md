# DOCUMENT 2 — FINORA Database Requirements Specification

| Item | Value |
| --- | --- |
| Version | 1.0 (Draft) |
| Date | 7 October 2026 |
| Sources | FINORA BRD v1.0, FINORA SRS v1.0 |
| Level | Conceptual / logical data requirements. No SQL, no EF Core entities, no final ERD. |

**Conventions.** "Identifier" = conceptual primary identifier (technical key type is decided later). **R** = required, **O** = optional. **Derived** = calculated, not stored (unless justified). **TBD — Requires Architectural/Product Decision** marks undecided items. Entities are included only if justified by a BRD/SRS requirement.

---

## 1. Principles

| ID | Principle |
| --- | --- |
| DB-P-01 | Accounting data is the trusted financial source; other financial views derive from it or reconcile to it (BRU-04). |
| DB-P-02 | Every financial record keeps a reference to its source business transaction (BRU-06). |
| DB-P-03 | Business history is preserved: records with business history are deactivated/cancelled/reversed, not physically deleted (BRP-05, BRP-01). |
| DB-P-04 | Monetary values use an exact decimal representation with defined precision (**TBD**, OQ-16). |
| DB-P-05 | Derived values are calculated unless a documented performance/audit reason requires persistence (§10). |
| DB-P-06 | Every entity records creation time/user; entities with business-significant changes record last-modified time/user and a concurrency version. |
| DB-P-07 | All timestamps are UTC. |

**Common attributes (all entities unless stated):** Identifier (R), CreatedAt (R), CreatedBy (R, or "system"), UpdatedAt (O), UpdatedBy (O), concurrency version (R for invoices, payments, journal entries, tasks, contracts; Recommendation), soft-delete/active flag where listed.

---

## 2. Database Domains

Identity & Security · Organization · CRM · Contracts & Services · Operations · Documents · Timesheets · Billing · Payments · Expenses · Accounting · Reporting · Notifications · Audit · AI (+ Background Jobs supporting async operations, listed under Reporting/AI/Operations as needed).

---

## 3. Entity Requirements

### 3.1 Identity & Security

| Entity | Purpose / Business Meaning | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **User** | System login identity (SRS-FR-001) | Identifier; login identifier (R, unique); password credential (R, managed by identity framework); status Active/Inactive/Locked (R); last login (O); linked Employee (O, unique) | 0..1 Employee; N:M Role | Unique login; one user per employee (TBC) | Create, status change, login/security events |
| **Role** | Business role (Admin, CEO/Management, Finance, HR, Sales, Manager, Employee) | Identifier; name (R, unique); description (O); system-role flag | N:M User; N:M Permission | Unique name; system roles not deletable | Changes audited |
| **Permission** | Named capability that protects an operation (SRS-AUTHZ-002) | Identifier; code (R, unique); description; module | N:M Role | Unique code; catalog **TBD** (§5 SRS) | Changes audited |
| **UserRole** (association) | Assigns roles to users (multi-role **TBD**) | User, Role, assigned-at, assigned-by | N:1 User, N:1 Role | Unique (User, Role) | Audited (permission-related) |
| **RolePermission** (association) | Grants permissions to roles | Role, Permission | N:1 each | Unique (Role, Permission) | Audited |
| **RefreshToken** | Supports refresh/rotation/revocation (SRS-AUTH-002–005) | Identifier; user; token hash (never raw token); expires-at; revoked-at; replaced-by; created-at | N:1 User | Token hash unique; expired/revoked unusable | Security events |

*Justification:* required by BR-FR-003–006. Permission-level records exist because BRD requires permission management; fine-grained mapping is TBD.

### 3.2 Organization

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Department** | Organizational unit (BR-FR-001) | Identifier; name (R, unique); parent department (O, hierarchy **TBD**); active (R) | 1:N Employee; self-reference optional | No cycles; name unique | Changes audited |
| **Employee** | Business person record (BR-FR-002) | Identifier; employee code (R, unique); full name (R); work email (R, unique); phone (O); job title (O); department (R); manager/reporting line (O, **TBD**); status Active/Inactive (R); hire date (O) | N:1 Department; 0..1 User; N:1 Employee (manager) | Inactive cannot receive new work | Create/update/status audited |

### 3.3 CRM

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Lead** | Potential customer (BR-FR-007/008) | Identifier; name/company (R); contact info (R at least one); source (O); status New/Contacted/Qualified/Disqualified (R); disqualification reason (O, R if disqualified); owner (R, Sales user) | 1:0..1 Opportunity (**TBD** if 1:N) | Valid statuses; reason when disqualified | Status changes |
| **Opportunity** | Qualified potential engagement (BR-FR-009/010) | Identifier; lead (R); expected value (R, ≥0); service interest (R, link to Service or text **TBD**); stage Open/Proposal/Negotiation/Won/Lost (R); lost reason (O); owner (R); closed-at (O) | N:1 Lead; 0..1 Client (conversion) | Won requires value & service interest; terminal states | Stage changes, conversion |
| **Client** | Customer record (BR-FR-011/012) | Identifier; name (R); legal/registration identifier (O, uniqueness **TBD**); contact details (R); address (O); status Active/Inactive (R); origin opportunity (O); owner (O) | 0..1 Opportunity (origin); 1:N Contract; 1:N Invoice | Duplicate rule **TBD**; no hard delete with history | Create, status changes |
| **CrmActivity** | Interaction notes (BR-FR-013, Should) | Identifier; related entity type & id (lead/opportunity/client); type; note; activity date; user | N:1 to one parent (polymorphic reference or separate links — **TBD**) | Parent must exist | Not audited (low sensitivity) |

### 3.4 Contracts & Services

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Service** | Catalog item (BR-FR-017) | Identifier; code (R, unique); name (R); category Accounting/Consulting/Tax/Audit (R); description (O); default billing basis (O, **TBD**); active (R) | 1:N ContractService | Unique code | Changes audited (Should) |
| **Contract** | Agreement with a client (BR-FR-014–016) | Identifier; contract number (R, unique); client (R); status Draft/Active/Suspended/Completed/Terminated (R); start date (R); end date (O); total value (O/R **TBD**); terms summary (O); owner (R); approval info (**TBD**); termination reason (O) | N:1 Client; 1:N ContractService; 1:N Invoice (via reference) | Start ≤ End; ≥1 ContractService before Active | Creation, every status change, value/term changes with old/new |
| **ContractService** | A service as contracted (instance) | Identifier; contract (R); service (R); agreed price (O); billing basis (O, **TBD**); status Pending/InProgress/Completed/Cancelled (R); quantity/scope description (O) | N:1 Contract; N:1 Service; 1:N Assignment | Unique (Contract, Service) unless repeated services are allowed (**TBD**); price ≥ 0 | Changes audited |

*Justification of ContractService:* N:M between Contract and Service with its own attributes (price, status) that drive assignments and billing (SRS-CRM-007).

### 3.5 Operations

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Assignment** | Delivery responsibility for a contracted service (BR-FR-018/019) | Identifier; assignment number (O); contract service (R); responsible manager (R, Employee); status Created/InProgress/OnHold/Completed/Cancelled (R); start/due dates (O); completed-at (O); description (O) | N:1 ContractService; N:1 Employee (manager); 1:N Task | Contract must be Active at creation; manager Active | Creation, reassignment, status |
| **Task** | Unit of work (BR-FR-020–022) | Identifier; assignment (R); title (R); description (O); priority (R); status To Do/In Progress/Blocked/Completed/Cancelled (R); deadline (R); assignee (R after assignment, Employee); completed-at (O); estimated effort (O, **TBD**) | N:1 Assignment; N:1 Employee (assignee); 1:N Timesheet entries; documents | Deadline rule **TBD**; one primary assignee (BRP-04) | Assignee changes, status history |
| **TaskStatusHistory** *(conditional)* | Track status transitions for progress and KPIs (on-time rate) | Task; old/new status; changed-by; changed-at | N:1 Task | Append-only | Itself history |
| **TaskAssignment** | **Not created** unless multiple assignees or assignee history is required. *Decision:* single assignee stored on Task; reassignment history is covered by audit. Revisit if BRD adds multi-assignee tasks (**TBD**). | — | — | — | — |

### 3.6 Documents

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Document** | File metadata (BR-FR-026/027) | Identifier; file name (R); content type (R); size (R); category (O); storage reference (R; mechanism **TBD — File Storage Strategy**); checksum (O, Recommendation); uploaded-by (R); uploaded-at (R); status Active/Deleted (soft) | 1:N DocumentLink | Allowed types/size **TBD** | Upload, delete, sensitive downloads |
| **DocumentLink** | Associates a document with a business entity (task, assignment, contract, client, expense) | Document (R); target entity type (R); target entity id (R) | N:1 Document; N:1 target (polymorphic reference — or dedicated link per target type, **TBD**) | Unique (Document, target); target must exist | Via document audit |

*Justification:* one document may support multiple contexts (e.g., an expense receipt and an assignment); association is separate from file metadata.

### 3.7 Timesheets

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Timesheet** (entry) | Time recorded against work (BR-FR-028/029) | Identifier; employee (R); task (R) or assignment (O **TBD**); work date (R); hours (R, >0); description (O); status Draft/Submitted/Approved/Rejected (**TBD**, OQ-02/03); approved-by/at (O); billable flag (O, **TBD**) | N:1 Employee; N:1 Task | Hours >0; ≤ daily cap **TBD**; no future date; employee = task assignee (or authorized) | Approval changes |

### 3.8 Billing

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Invoice** | Bill to a client (BR-FR-030–037) | Identifier; invoice number (R, unique); client (R); contract (O); status Draft/Issued/PartiallyPaid/Paid/Overdue/Cancelled (R); issue date (R at issue); due date (R at issue); subtotal (R); tax amount (R); discount amount (R); total (R — see derived data); currency (**TBD**); notes (O); cancelled/credit reason (O); journal entry reference (O) | N:1 Client; N:1 Contract (optional); 1:N InvoiceLine; 1:N Payment; 0..N JournalEntry (via source reference) | Subtotal, Tax, Discount ≥ 0; Discount ≤ Subtotal+Tax; Total = Subtotal + Tax − Discount; Due ≥ Issue; Issued invoices immutable (BRP-07) | Create, issue, status, cancel, credit, with old/new |
| **InvoiceLine** | Billed item (SRS-INV-002) | Identifier; invoice (R); description (R); quantity (R, >0); unit price (R, ≥0); line amount (derived or stored — §10); link to contract service (O); link to assignment/task/timesheet (O) | N:1 Invoice; N:1 ContractService (optional) | Belongs to exactly one invoice | With invoice |

### 3.9 Payments

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Payment** | Money received on an invoice (BR-FR-033/034) | Identifier; invoice (R); amount (R, >0); payment date (R); method (O/R **TBD**); reference (O); status Recorded/Reversed (R); reversal of payment (O, self-reference); idempotency key (R, unique per user/operation); recorded-by (R); journal entry reference (O) | N:1 Invoice; 0..1 JournalEntry; self (reversal) | Amount >0; Σ valid payments ≤ invoice total (BRP-06, Proposed); invoice must be payable state | Create, reversal |

### 3.10 Expenses

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **ExpenseCategory** | Managed list for categorization (BR-FR-039) | Identifier; name (R, unique); linked expense account (O, **TBD** mapping); active | 1:N Expense | Unique name | Changes audited (Should) |
| **Expense** | Company cost (BR-FR-038–041) | Identifier; amount (R, >0); expense date (R); category (R); description (R/O); status Recorded/Approved/Rejected (**TBD**); context links: contract (O), assignment (O), department (O); recorded-by (R); journal entry reference (O) | N:1 ExpenseCategory; N:1 Contract/Assignment/Department (optional); documents via DocumentLink | Amount >0; date not future (TBC) | Create, status, category changes |

### 3.11 Accounting

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Account** | Chart of accounts (BR-FR-042) | Identifier; code (R, unique); name (R); type Asset/Liability/Equity/Revenue/Expense (R); parent account (O); normal balance side (derivable from type); active (R); allows manual posting (O, **TBD**) | Self-hierarchy; 1:N JournalEntryLine | Unique code; no cycles; inactive accounts cannot receive new lines | Changes audited |
| **JournalEntry** | Balanced financial record (BR-FR-043–046) | Identifier; entry number (R, unique, scheme **TBD**); entry date (R); reference (O); description (R); status Draft/Posted/Reversed (R); source type (O) & source id (O) (e.g., Invoice, Payment, Expense, Manual); posted-by/at (O); reverses entry (O, self-reference); fiscal period (O, **TBD**) | 1:N JournalEntryLine; N:1 source (Invoice/Payment/Expense) ; self (reversal) | Σ debit = Σ credit before posting; ≥2 lines; Posted immutable (**Proposed**) ; source mandatory for system-generated entries | Create, post, reverse |
| **JournalEntryLine** | Debit/credit line | Identifier; journal entry (R); account (R); debit amount (R, ≥0); credit amount (R, ≥0); description (O); line order | N:1 JournalEntry; N:1 Account | Exactly one of debit/credit > 0; cascade follows entry immutability | With entry |
| **FiscalPeriod** | **Conditional** — only if period closing is adopted (BRP-11, OQ-19) | Identifier; name; start/end; status Open/Closed | 1:N JournalEntry | No overlap; closed blocks posting | If adopted: open/close audited |
| **General Ledger** | **Not a separate entity.** Defined as the logical view of Posted JournalEntryLines per Account ordered by date. | — | — | — | — |
| **AccountBalance** | **Not stored by default** (derived). Optional period/as-of snapshot only if performance requires (§10). | (if adopted) account, period/date, debit total, credit total, closing balance, calculated-at | N:1 Account | Must reconcile to ledger | Snapshot job logged |

### 3.12 Reporting

| Entity | Purpose | Notes |
| --- | --- | --- |
| **ReportRun** *(conditional)* | Persist asynchronous large-report runs (SRS-BG) | Attributes: Identifier; report type; parameters/scope; requesting user; status; requested/completed time; result reference. Required **only** because large reports may be background operations. Report *content* is not stored as financial truth; it can be regenerated. Result retention **TBD**. |
| Report definitions / KPI values | **Not stored.** KPIs and reports are calculated from accounting/operational data (§10). Cached KPI snapshots allowed only as disposable cache. |  |

### 3.13 Notifications

| Entity | Purpose | Important Attributes | Relationships | Constraints | Audit |
| --- | --- | --- | --- | --- | --- |
| **Notification** | The notification content as an event occurrence (SRS-RT-004, 006) | Identifier; type (R, e.g., N-02); priority (R); title (R); message (R); related entity type & id (O); created-at (R); expiry (O, **TBD**) | 1:N UserNotification | Content must not include data beyond recipients' authorization | Not audited (except security/permission types) |
| **UserNotification** | Per-recipient delivery state | Identifier; notification (R); recipient user (R); read flag/read-at (R/O); delivered-at (O); dismissed (O) | N:1 Notification; N:1 User | Unique (Notification, User) | — |
| **NotificationPreference** | **Conditional** — only if preferences are required (BR-FR-070, Could, OQ-04) | user; notification type; enabled | N:1 User | Unique (User, type) | — |

*Persistence decision:* persisted — task, financial, workflow, security/permission notifications and job completion (N-01…N-15, N-17, N-18) to support reconnection and history. **Not persisted:** transient live-refresh signals (dashboard refresh) — no data justification.

### 3.14 Audit

| Entity | Purpose | Important Attributes | Constraints |
| --- | --- | --- | --- |
| **AuditLog** | Append-only history (SRS-AUD-001) | Identifier; timestamp (R); acting user (R / system); action type (R); entity type (R); entity identifier (R); outcome (R); old values (O, structured text/serialized); new values (O); related financial reference (O: invoice/payment/journal entry id); correlation id (O); client info (e.g., source IP, **TBD**) | No update/delete via application; sensitive secrets never stored; old/new values for financial, contract, permission changes (R for those) |

*Do not over-engineer:* a single audit table with entity type/id and structured change details is sufficient; one audit table per module is not required.

### 3.15 AI and Background Jobs

| Entity | Purpose | Persistence Decision |
| --- | --- | --- |
| **BackgroundJob** | Tracks asynchronous operations (SRS-BG-001) — type, requester, parameters/scope summary, state, attempts, timestamps, error summary, result reference | **Required** if background processing is adopted (BR-FR-074, Should). Storage mechanism may be the job library's own store — **TBD** (SRS-BG-007). |
| **AIRequest** | Records who asked what type of analysis, scope summary, time, status | **Required for audit** (SRS-AI-010) — minimal: user, analysis type, period/scope summary, status, timestamps. Do **not** store raw sensitive prompts/context by default. |
| **AIResult / Insight** | Stored generated output (facts block + commentary) | **Conditional (TBD)**: Needed for async delivery (result retrieval) and for dashboard "latest insights." Recommendation: persist results with expiry; store facts block as supplied numbers + generated text; retention **TBD**. Not a source of financial truth. |
| **Anomaly Flag** | Flagged expense with reason, score, reviewed state | **Required if anomaly detection is implemented** (BR-FR-063): expense reference, reason, detected-at, status (Open/Reviewed/Dismissed), reviewer. Needed so users can review and so repeats aren't re-notified. |
| Forecast results | Persist only as AIResult/ReportRun; no separate entity. |  |
| Financial Analysis (synchronous, immediate) | No persistence required beyond AIRequest audit. |  |

---

## 4. Relationships

| # | Entity A | Relationship | Entity B | Cardinality | Business Reason |
| --- | --- | --- | --- | --- | --- |
| R1 | User | has | Role | N:M (via UserRole) | Role-based access (multi-role TBD) |
| R2 | Role | grants | Permission | N:M (RolePermission) | Permission-based access |
| R3 | User | is linked to | Employee | 1:0..1 | Login belongs to a person |
| R4 | User | owns | RefreshToken | 1:N | Session management |
| R5 | Department | contains | Employee | 1:N | Organizational structure |
| R6 | Department | parent of | Department | 1:N (optional) | Hierarchy (TBD) |
| R7 | Employee | manages | Employee | 1:N (optional, TBD) | Reporting line |
| R8 | Lead | becomes | Opportunity | 1:0..1 (or 1:N TBD) | Qualified lead conversion |
| R9 | Opportunity | converts to | Client | 1:0..1 | Won business |
| R10 | Client | has many | Contract | 1:N | Agreements per client |
| R11 | Contract | contains | ContractService | 1:N | Contracted deliverables |
| R12 | Service | is instantiated as | ContractService | 1:N | Catalog vs contract |
| R13 | ContractService | is delivered through | Assignment | 1:N (mostly 1:1; TBD) | Delivery ownership |
| R14 | Employee | is responsible for | Assignment (as manager) | 1:N | Accountability |
| R15 | Assignment | contains | Task | 1:N | Work breakdown |
| R16 | Employee | is assigned | Task | 1:N | Allocation |
| R17 | Task | has | Timesheet | 1:N | Effort tracking |
| R18 | Employee | records | Timesheet | 1:N | Time ownership |
| R19 | Document | is associated with | Task/Assignment/Contract/Client/Expense | N:M (DocumentLink) | Evidence |
| R20 | Client | is billed by | Invoice | 1:N | Billing |
| R21 | Contract | is referenced by | Invoice | 1:N (optional) | Origin traceability |
| R22 | Invoice | contains | InvoiceLine | 1:N | Itemization |
| R23 | InvoiceLine | may reference | ContractService / Task / Timesheet | N:0..1 each | Billable-work origin |
| R24 | Invoice | receives | Payment | 1:N | Partial/multiple payments |
| R25 | ExpenseCategory | classifies | Expense | 1:N | Reporting |
| R26 | Expense | may relate to | Contract / Assignment / Department | N:0..1 each | Context |
| R27 | JournalEntry | contains | JournalEntryLine | 1:N (≥2) | Double entry |
| R28 | Account | is referenced by | JournalEntryLine | 1:N | Ledger |
| R29 | Account | parent of | Account | 1:N (optional) | Chart hierarchy |
| R30 | Invoice / Payment / Expense | is source of | JournalEntry | 1:N (usually 1:1 or 1:2 incl. reversal) | Financial traceability |
| R31 | JournalEntry | reverses | JournalEntry | 1:0..1 | Corrections (Proposed) |
| R32 | Payment | reverses | Payment | 1:0..1 | Payment correction |
| R33 | Notification | is delivered as | UserNotification | 1:N | Per-recipient state |
| R34 | User | receives | UserNotification | 1:N | Notification inbox |
| R35 | User | performs | AuditLog (as actor) | 1:N | Accountability |
| R36 | AuditLog | refers to | any entity (by type + id) | N:1 (logical) | Traceability; intentionally not a hard FK |
| R37 | User | requests | AIRequest / BackgroundJob | 1:N | Ownership of async/AI work |
| R38 | AIRequest | produces | AIResult | 1:0..1 | Persisted insight (conditional) |
| R39 | Expense | may be flagged by | AnomalyFlag | 1:N | Review workflow |
| R40 | FiscalPeriod | includes | JournalEntry | 1:N | Only if adopted |

*Not created:* direct Lead→Contract, Task→Invoice, or Report→Entity relationships; they are navigated through the chain above.

---

## 5. Database Constraints

| ID | Category | Constraint |
| --- | --- | --- |
| DB-C-01 | Required fields | Fields marked R in §3 are mandatory. |
| DB-C-02 | Uniqueness | User login; Employee code & email; Role name; Permission code; Service code; Contract number; Invoice number; Account code; Journal entry number; ExpenseCategory name; (User,Role); (Role,Permission); (Notification,User); idempotency key per operation. |
| DB-C-03 | Referential integrity | Every foreign reference must resolve; no orphaned child records (lines, tasks, payments, journal lines). |
| DB-C-04 | Valid status values | Status fields restricted to the defined sets; transitions validated by the application, final-state records protected. |
| DB-C-05 | Positive amounts | Payment amount > 0; Expense amount > 0; Invoice quantity > 0; unit price, tax, discount ≥ 0; journal line amounts ≥ 0 with exactly one side > 0. |
| DB-C-06 | Invoice integrity | Total = Subtotal + Tax − Discount; Discount ≤ Subtotal + Tax; Subtotal = Σ line amounts. |
| DB-C-07 | Payment integrity | Σ valid (non-reversed) payments per invoice ≤ invoice total (BRP-06, Proposed; overpayment policy **TBD**). |
| DB-C-08 | Journal integrity | Σ debit = Σ credit per journal entry at posting; a Posted entry cannot be unbalanced (BRU-01). |
| DB-C-09 | Posted immutability | Posted entries/lines are immutable — **Proposed / TBD** (BRP-01). |
| DB-C-10 | Date constraints | Contract start ≤ end; invoice due ≥ issue; payment/expense/timesheet dates not future (TBC); task deadline rules (**TBD**). |
| DB-C-11 | Ownership constraints | Leads/opportunities/clients/contracts have an owner (R for lead/opportunity/contract); tasks have an assignee once assigned; timesheets belong to an employee who is permitted to work on the task. |
| DB-C-12 | Authorization-related boundaries | Data needed for scope filtering (owner, manager, assignee, department) is stored on relevant records so that scope can be enforced on queries; AI context assembly uses the same data. |
| DB-C-13 | Traceability | System-generated JournalEntry has a mandatory source type/id; Payment ↔ Invoice mandatory; InvoiceLine references origin where applicable. |
| DB-C-14 | Protected deletion | Clients, contracts, invoices, payments, journal entries, audit records cannot be physically deleted by application operations. |
| DB-C-15 | Exact numerics | Money columns use exact decimal with defined precision/scale (**TBD**). |

---

## 6. Financial Data Model Requirements

**Traceability chain:** `Lead → Opportunity → Client → Contract → ContractService → Assignment → Task → (Timesheet/Document) → InvoiceLine → Invoice → Payment → JournalEntry (source = Invoice/Payment/Expense) → JournalEntryLine → Account → (derived) Ledger → AccountBalance → Trial Balance → Reports → AI Context`

| ID | Requirement |
| --- | --- |
| DB-F-01 | Every system-generated JournalEntry stores **source type and source id** referencing the Invoice, Payment, or Expense that caused it. Manual entries are explicitly typed "Manual" with a reason/reference. |
| DB-F-02 | Invoice → ContractService/Contract references and InvoiceLine → origin references allow navigation from revenue back to the contract, client, and opportunity. |
| DB-F-03 | A Payment cannot exist without an Invoice; Invoice cannot be physically deleted if Payments or JournalEntries reference it. |
| DB-F-04 | Source transactions retain the reference to their journal entries (or are discoverable via source reference) so a drill-down works in both directions. |
| DB-F-05 | Financial records may be disconnected from their source only through an explicit, audited, justified action (e.g., manual adjustment, opening balance) and must be typed accordingly. |
| DB-F-06 | **Corrections:** reversal creates a new JournalEntry that references the original; original remains (Proposed/TBD). Reversed payments create a compensating Payment record. |
| DB-F-07 | Ledger and balance data exist **only** as functions of Posted journal lines. |
| DB-F-08 | Reconciliation views/checks: Σ invoice remaining balances = receivable account balance (given accounting policy, OQ-11); trial balance debit total = credit total; payments total per invoice = Σ related cash postings. |
| DB-F-09 | Posting and the associated audit record are stored transactionally together (SRS-AUD-004). |
| DB-F-10 | Opening balances/migration entries: **TBD** (A-09). |

---

## 7. Accounting Data Requirements

**Chart of Accounts:** code (R, unique), name (R), type (R), parent (O), active flag (R); optional attributes: allows manual entries, cash/bank flag (to support Cash Flow — **TBD**), receivable control flag (to support A/R reconciliation — **TBD**). Seed chart **TBD** (A-07).

**Journal Entries:** entry date, reference, description, status (Draft/Posted/Reversed), source type/id, posted-by/at, reversal link, optional fiscal period.

**Journal Entry Lines:** account, debit, credit, description, ordering.

**Rules:** Σ debit = Σ credit; an unbalanced entry is never valid as Posted; at least two lines; inactive accounts cannot receive new lines; amounts positive; single currency (**TBD**).

**Fiscal periods:** *Conditional requirement.* If period closing is adopted (OQ-19): periods are non-overlapping, closed periods reject new postings/back-dating, reopening is audited. Until decided, entries carry a posting date only.

---

## 8. Invoice Data Requirements

| Item | Requirement |
| --- | --- |
| Invoice | Fields per §3.8; number unique; links to Client (R), Contract (O). |
| InvoiceLine | quantity × unit price = line amount; origin links optional. |
| Subtotal | Σ line amounts (derived or stored with consistency check). |
| Tax / Discount | Stored as amounts at invoice level (per-line tax/discount **TBD**; tax rate/ID reference **TBD**). |
| Total | Subtotal + Tax − Discount. |
| Due date | R at issue. |
| Status | Draft/Issued/PartiallyPaid/Paid/Overdue/Cancelled. |
| Payments | 1:N. |
| Remaining balance | **Derived:** Total − Σ valid payments. |

---

## 9. Payment Data Requirements

Attributes: invoice (R), amount (>0), payment date, method (**TBD** list), reference, status, reversal link, idempotency key, journal entry reference (or discoverable through source reference). Constraints: DB-C-05, DB-C-07. Payment methods list and whether bank/cash account selection is needed for accounting: **TBD**.

---

## 10. Normalization & Derived Data

**Normalization.** Third normal form as default. No multi-value columns (e.g., roles, documents, services use association entities). Reference data (Service, ExpenseCategory, Role, Permission, Account) in their own entities. Addresses/contacts remain attributes of Client/Lead (separate contact entity **not** justified in BRD; multiple contacts per client **TBD**).

**Justified denormalization**

| Item | Reason |
| --- | --- |
| Invoice Subtotal/Tax/Discount/Total stored | Issued invoices are legal/financial documents: values must remain fixed even if prices change; also reduces recomputation. Consistency with lines enforced (DB-C-06). |
| InvoiceLine unit price copied from ContractService | Price at billing time must be preserved. |
| Source type/id on JournalEntry (and optional JournalEntry reference on Invoice/Payment) | Traceability and fast drill-down. |
| Client name snapshot on invoice (O, **TBD**) | Document immutability if client details change. |

**Derived vs Stored**

| Value | Default | Persistence allowed when |
| --- | --- | --- |
| Invoice Total | Stored at issue (see above), validated | Always stored for issued invoices (audit/legal reasons) |
| Line amount | Derived | May store for reporting performance |
| Remaining Balance | **Derived** (Total − Σ valid payments) | May be stored on Invoice as a cached column only with transactional update and reconciliation (performance for A/R lists) — **TBD** |
| Invoice status (PartiallyPaid/Paid/Overdue) | Stored status maintained transactionally; Overdue determined by scheduled process | Needed for filtering/notifications |
| Account Balance | **Derived** from posted lines | Snapshot per period only if performance requires |
| Trial Balance, P&L, Cash Flow, A/R | **Derived** | Never primary data; ReportRun only for async results |
| KPIs | **Derived** | Cached snapshots disposable |
| Assignment progress | **Derived** from tasks | Optional cache |
| Task overdue flag | **Derived** (deadline vs now & status) | — |
| Workload | **Derived** | — |

---

## 11. Database Integrity

| ID | Requirement |
| --- | --- |
| DB-I-01 | **Referential integrity** enforced at the database level for all required relationships; restricted deletes for history-bearing parents. |
| DB-I-02 | **Financial integrity:** constraints DB-C-05–09; checks for imbalance detected at posting and by periodic reconciliation. |
| DB-I-03 | **Transaction consistency:** payment recording, invoice issue, journal posting (with audit) are single atomic transactions. |
| DB-I-04 | **Concurrency:** optimistic concurrency for invoices, payments (via invoice), tasks, contracts, journal entries; serialization needed when updating balances/status derived from payments — mechanism **TBD**. |
| DB-I-05 | **Soft deletion:** applies to Client, Employee, Service, Account, Document, ExpenseCategory, User (use Active/Inactive status instead of deletion). Financial documents (invoice, payment, journal entry) use Cancelled/Reversed states, not deletion. Strategy details **TBD** (e.g., global filter vs status). |
| DB-I-06 | **Auditability:** AuditLog is append-only and not subject to cascade deletes. |
| DB-I-07 | **Retention:** see §13. |
| DB-I-08 | **Backup/restore:** RPO/RTO **TBD — Requires Performance/SLA Decision**. |
| DB-I-09 | **Migration/seed data:** roles, permissions, chart of accounts, expense categories, service catalog require seed data (content **TBD**). |

---

## 12. Logical Indexing Requirements

*(Logical only; final index design after query profiling.)*

| Query Pattern | Access Needs |
| --- | --- |
| User lookup / sign-in | By login identifier (unique); by refresh token hash |
| Employee/department lookup | By code, email, department, status |
| Client lookup | By name (search), identifier, status, owner |
| Lead/opportunity lists | By owner, status/stage, created date |
| Contract lookup | By number, client, status, dates |
| Assignment/task filtering | Tasks by assignee + status + deadline; by assignment; assignments by manager + status; overdue/approaching deadline scans |
| Timesheet | By employee + date; by task |
| Invoice lookup | By number, client, status, due date (overdue scans), issue date range, contract |
| Payment lookup | By invoice; by date range |
| Expense lookup | By category, date, status, context; anomaly review by date/category |
| Journal entries | By date range, status, source type+id, entry number |
| Account ledger | JournalEntryLine by account + entry date (posted only); by journal entry |
| Trial balance / reports | Aggregations by account and period over posted lines |
| Notification retrieval | UserNotification by user + read state + created date |
| Audit search | By entity type+id, user, action, date range, financial reference |
| Background jobs | By user, state, created date |
| Document lookup | By linked entity |

---

## 13. Data Retention

| Data | Requirement |
| --- | --- |
| Financial records (invoices, payments, journal entries, ledger) | Retained; never deleted by application features; period: **TBD — Business/Legal Retention Policy** |
| Audit records | Append-only; period **TBD — Business/Legal Retention Policy** (OQ-17) |
| Documents | Retention and deletion rules **TBD — Business/Legal Retention Policy**; soft delete at minimum |
| Notifications | Retention/archiving **TBD** (Recommendation: shorter than financial data; persisted for history) |
| AI requests / results | Retention **TBD**; minimize sensitive data; results disposable |
| Background jobs / report runs | Retention **TBD** |
| Refresh tokens | Purged after expiry (technical) |
| Personal data of employees/clients | Privacy obligations **TBD** (no legal requirement is assumed here) |

---

## 14. Notification Persistence Summary

| Category | Persist? | Reason |
| --- | --- | --- |
| Task events (N-01–06) | Yes | Accountability; reconnection |
| Financial events (N-07–11) | Yes | History; Finance review |
| Workflow events (N-12–14) | Yes | Action tracking |
| System/security (N-15, N-16) | Yes | Security awareness |
| Background results (N-17), anomaly (N-18) | Yes | Result delivery |
| Live refresh/typing/presence | No | No business value to store |

---

## 15. Traceability Matrix (BRD → SRS → Process → Entity → Constraint)

| BRD Requirement | SRS Requirement | Business Process | Database Entity | Important Relationship / Constraint |
| --- | --- | --- | --- | --- |
| BR-FR-003–006 | SRS-FR-001–008, SRS-AUTH-\* | Access control | User, Role, Permission, UserRole, RolePermission, RefreshToken | R1–R4; unique login; audited |
| BR-FR-001–002 | SRS-FR-009–011 | Organization | Department, Employee | R3, R5–R7 |
| BR-FR-007–008 | SRS-FR-012–013 | WF-01 | Lead | status set; reason if disqualified |
| BR-FR-009–010 | SRS-FR-014–015 | WF-01 | Opportunity | R8; Won rules |
| BR-FR-011–013 | SRS-FR-016–019 | WF-01 | Client, CrmActivity | R9; no hard delete |
| BR-FR-014–017 | SRS-FR-020–024 | WF-02 | Contract, ContractService, Service | R10–R12; Start ≤ End |
| BR-FR-018–019 | SRS-FR-025–026 | WF-03 | Assignment | R13–R14 |
| BR-FR-020–025 | SRS-FR-027–032 | WF-04 | Task, TaskStatusHistory | R15–R16; single assignee |
| BR-FR-026–027 | SRS-FR-033–034 | WF-05 | Document, DocumentLink | R19 |
| BR-FR-028–029 | SRS-FR-035–036 | WF-05 | Timesheet | R17–R18; hours >0 |
| BR-FR-030–032, 036–037 | SRS-FR-037–041, 044 | WF-06 | Invoice, InvoiceLine | R20–R23; DB-C-06 |
| BR-FR-033–035 | SRS-FR-042–043, 045 | WF-07 | Payment | R24, R32; DB-C-07 |
| BR-FR-038–041 | SRS-FR-046–050 | Expense management | Expense, ExpenseCategory | R25–R26 |
| BR-FR-042–046 | SRS-FR-051–055 | WF-08 | Account, JournalEntry, JournalEntryLine, FiscalPeriod (cond.) | R27–R31; DB-C-08–09 |
| BR-FR-047–050 | SRS-FR-056–059 | WF-08/09 | Ledger (view), AccountBalance (derived) | DB-F-01–08 |
| BR-FR-051–061 | SRS-FR-060–070 | WF-09/10 | Derived; ReportRun (cond.) | Reconciliation checks |
| BR-FR-062–067 | SRS-FR-071–076 | WF-11 | AIRequest, AIResult (cond.), AnomalyFlag (cond.) | R37–R39 |
| BR-FR-068–070 | SRS-FR-077–079 | WF-12 | Notification, UserNotification, NotificationPreference (cond.) | R33–R34 |
| BR-FR-071 | SRS-FR-080 | Events | — (no entity) | Events raised after commit |
| BR-FR-072–073 | SRS-FR-081–082 | WF-13 | AuditLog | R35–R36 |
| BR-FR-074 | SRS-FR-083 | Async | BackgroundJob | R37 |

**Full chain trace:** CRM (Lead/Opportunity/Client) → Contract → ContractService → Assignment → Task → InvoiceLine/Invoice → Payment → JournalEntry/Line → Account → (derived) Balance/Trial Balance → Reports → AI context (BRD AC-13 can be tested by walking these references).

---

## 16. Data Model Open Questions

| ID | Question | Related |
| --- | --- | --- |
| DM-OQ-01 | Fiscal period model and closing | BRP-11, OQ-19 |
| DM-OQ-02 | Multi-currency support / single currency definition | OQ-16 |
| DM-OQ-03 | Tax model (single/multiple, rate entity, inclusive/exclusive, per line vs invoice) | OQ-16 |
| DM-OQ-04 | Multi-company/branch support | Out of scope; confirm |
| DM-OQ-05 | Customer portal (affects Client–User relationship) | OQ-01 |
| DM-OQ-06 | File storage strategy | SRS-TBD-05 |
| DM-OQ-07 | Notification persistence scope and retention | §14 |
| DM-OQ-08 | AI result persistence and retention | §3.15 |
| DM-OQ-09 | Soft-delete strategy (status vs global filter) | DB-I-05 |
| DM-OQ-10 | Audit retention and old/new value format | OQ-17 |
| DM-OQ-11 | Financial period closing, back-dating | OQ-19 |
| DM-OQ-12 | Is Remaining Balance cached on Invoice? | §10 |
| DM-OQ-13 | Payment method list; bank/cash accounts | §9 |
| DM-OQ-14 | Multiple roles per user; permission catalog | OQ-14 |
| DM-OQ-15 | Supplier/vendor and bill model for Accounts Payable | OQ-15 |
| DM-OQ-16 | Lead→Opportunity cardinality (1:1 vs 1:N) | §4 R8 |
| DM-OQ-17 | One service per assignment vs grouped; multi-assignee tasks | OQ-13, §3.5 |
| DM-OQ-18 | Billing basis and how billable work is determined | OQ-12 |
| DM-OQ-19 | Client duplicate-detection attributes; multiple contacts per client | §3.3 |
| DM-OQ-20 | Polymorphic vs dedicated link tables (documents, CRM activities) | §3.3, 3.6 |
| DM-OQ-21 | Opening balances / legacy migration | A-09 |
| DM-OQ-22 | Journal entry numbering scheme and invoice number gaps | SRS-JE-008, SRS-INV-010 |

---

## 17. Final Consistency Check (both documents)

1. Every BR-FR group has SRS requirements (SRS §27) and data support (§15 above).
2. Each SRS requirement traces to a BRD requirement or is flagged as a technical Recommendation/TBD.
3. Every entity is justified by a requirement; conditional entities (FiscalPeriod, NotificationPreference, ReportRun, AIResult, AnomalyFlag, TaskStatusHistory) are marked conditional; TaskAssignment and AccountBalance/Ledger tables are deliberately **not** created.
4. Financial calculations are consistent: Total = Subtotal + Tax − Discount; Remaining = Total − Σ payments; Σ debit = Σ credit.
5. Accounting is the trusted source: ledger and balances derive solely from Posted lines; reports derive from them; AI uses backend-calculated results only.
6. AI never persists as financial truth; AI persistence is minimal and conditional.
7. SignalR requirements correspond to the BRD notification catalog; persistence supports reconnection.
8. MediatR/CQRS requirements correspond to BRD command/query examples.
9. Audit covers financial operations, permissions, and contracts; audit writes are transactional with financial operations (Recommendation).
10. Authorization/data-scope fields exist on entities so scope can be enforced for queries, real-time, and AI.
11. Proposed rules (posted-entry immutability, payment ≤ balance, invoice immutability after issue) remain **Proposed/TBD**.
12. No code, SQL, or final ERD is included; ERD can be built from §3–§5 once the TBD items in §16 and SRS §28 are resolved.