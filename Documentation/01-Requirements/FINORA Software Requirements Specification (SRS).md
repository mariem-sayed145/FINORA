# DOCUMENT 1 — FINORA Software Requirements Specification (SRS)

| Item | Value |
| --- | --- |
| Version | 1.0 (Draft) |
| Date | 7 October 2026 |
| Source of truth | FINORA BRD v1.0 (IDs: BR-FR-xxx, BRU-xx, BRP-xx, AC-xx, N-xx, EV-xx, WF-xx, OQ-xx) |
| Companion | FINORA Database Requirements Specification (Document 2) |

**Conventions**

- **Recommendation** = technical suggestion, not approved.
- **TBD — Requires Architectural/Product Decision** = undecided; carried over from BRD Open Questions (OQ) where applicable.
- **TBD — Requires Performance/SLA Decision** = measurable target not defined.
- Requirement IDs: `SRS-FR-nnn` (functional), `SRS-NFR-nnn` (non-functional), `SRS-API-nnn`, `SRS-ERR-nnn`.
- Priority: MoSCoW, inherited from the BRD unless stated.
- No code, SQL, or final ERD appears in this document.

---

## 1. System Overview

**Purpose.** FINORA is the backend of an integrated, AI-assisted financial ERP for a financial services company (Accounting, Consulting, Tax, Audit). It implements one connected lifecycle: Lead → Opportunity → Client → Contract → Service → Assignment → Task → Document/Timesheet → Invoice → Payment → Journal Entry → Ledger → Reports → Dashboard → AI Analysis.

**Scope.** An ASP.NET Core Web API backend exposing business commands and queries, real-time notifications, background processing, auditing, and AI-assisted analysis. Frontend design is out of scope.

**Major capabilities.** Identity/access control; organization and employees; CRM; contracts and services; assignments and tasks; documents; timesheets; invoicing; payments; expenses; accounting core; reports and dashboards; AI financial intelligence; real-time notifications; business events; audit trail; background processing.

**Architecture (intended, from project brief).** Clean Architecture; ASP.NET Core Web API; SQL Server; EF Core; ASP.NET Identity; JWT; role/permission authorization; MediatR with CQRS-style separation; SignalR; AI services.

**External systems.** (1) AI provider — **TBD — AI Provider/Model**. (2) File storage — **TBD — File Storage Strategy**. (3) Email/SMS — not defined in BRD → not in scope.

**Boundaries.** Inside: all FINORA business logic, data, notifications, auditing. Outside: AI model internals, client devices/UI, bank/payment gateways (BRD Out of Scope), customer portal (TBD, OQ-01).

**Layering (high level, for later architecture document).**

| Layer | Responsibility |
| --- | --- |
| Domain | Entities, business rules (balanced entries, invoice math), domain events |
| Application | Commands, queries, validators, authorization checks, event handlers, orchestration of AI flow |
| Infrastructure | Persistence, identity, file storage, AI provider client, notification delivery, background processing, audit persistence |
| API | HTTP interface, authentication middleware, real-time connection endpoint, error mapping |

---

## 2. Actors & System Interactions

| Actor | Responsibilities | Allowed Capabilities (summary) | Main Interactions | Data Scope |
| --- | --- | --- | --- | --- |
| Admin | User/role/permission administration | Manage accounts, roles, permissions; view audit (TBD scope); receive admin alerts | Identity, authorization, audit | System-administration data; access to business/financial data **TBD** (OQ-14) |
| CEO / Management | Monitor performance | View reports, KPIs, dashboards; request AI analysis; approvals (TBD) | Reports, dashboards, AI | Company-wide financial and operational data (**TBC**) |
| Finance | Billing, payments, expenses, accounting | Create/manage invoices, payments, expenses, journal entries, reports | Billing, accounting, reports | Financial data company-wide |
| HR | Employee/org data | Manage employees and departments | Organization | Employee/organization data |
| Sales | CRM | Manage leads, opportunities, clients, contracts | CRM, contracts | CRM data; ownership-based scope **TBD** |
| Manager | Delivery | Create assignments' tasks, allocate employees, monitor | Assignments, tasks, workload | Own/ department assignments and team (scope **TBD**) |
| Employee | Execute work | View own tasks, update status, submit documents/timesheets | Tasks, documents, timesheets | Own tasks and own timesheets |
| Customer / Client | Not an actor in this release | None (portal **TBD**, OQ-01) | — | — |
| AI Service | Produces analysis | Receives only system-prepared structured context | AI flow | Only data supplied by FINORA for a request |
| Notification Delivery (internal) | Delivers real-time messages | Subscribes authenticated users to their own events | Real-time | Recipient-specific |

No exact permission matrix is defined by the BRD; see **TBD Permission Matrix** in Section 5.

---

## 3. Functional Requirements

Columns: **ID | Name | Description | Actor | Preconditions | Validation / Business Rules | Expected Result / Errors | Priority | BRD Ref**

### 3.1 Authentication & Identity (details in §4)

| ID | Name | Description | Actor | Pre | Validation / Rules | Result / Errors | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-001 | Create user account | System creates a user account linked to an employee | Admin | Employee exists, no account yet | One account per employee (**TBC**); unique login identifier; password policy **TBD** | Account created Active; ERR: duplicate, employee not found | Must | BR-FR-003 |
| SRS-FR-002 | Sign in | User authenticates | Any | Active account | Credentials valid | Tokens issued; ERR: invalid credentials, locked/inactive | Must | BR-FR-003, 005 |
| SRS-FR-003 | Sign out / invalidate | User ends session; tokens can be invalidated | Any | Signed in | — | Refresh token revoked | Must | BR-FR-003 |
| SRS-FR-004 | Deactivate account | Disable a user's access | Admin | Account exists | Cannot remove last Admin | Account Inactive; sessions invalidated; audited | Must | BR-FR-003, 006 |

### 3.2 Authorization

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-005 | Assign role | Assign one or more roles to a user | Admin | User exists | Multiple roles per user **TBD** (OQ-14) | Role effective on next token/permission evaluation; audited; N-15 | Must | BR-FR-004, 006 |
| SRS-FR-006 | Manage permissions | Define role–permission relations | Admin | Role exists | Permission catalog **TBD** | Changes audited | Must | BR-FR-004, 006 |
| SRS-FR-007 | Enforce authorization on every operation | Each command/query checks authorization before business logic | System | — | See §5 | Forbidden → ERR-403 | Must | BR-FR-005 |
| SRS-FR-008 | Enforce data scope | Queries return only data within the user's scope | System | — | Scope rules **TBD** per role | Out-of-scope data never returned | Must | BR-FR-005, 066 |

### 3.3 Organization & Employees (details in §6)

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-009 | Manage departments | Create/update/deactivate departments | HR | — | Unique name; hierarchy depth **TBD** | Structure available | Must | BR-FR-001 |
| SRS-FR-010 | Manage employees | Create/update/deactivate employee | HR | Department exists | Required identity fields; unique employee code/email | Employee directory; audited | Must | BR-FR-002 |
| SRS-FR-011 | Employee status | Active/Inactive; inactive cannot receive new tasks | HR | — | Existing open tasks must be reassigned or flagged | Warning/ERR on assignment | Must | BR-FR-002 |

### 3.4 CRM — Leads, Opportunities, Clients

States below are **proposed** (BRD defines lead qualification and opportunity Won/Lost but not all states).

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-012 | Create lead | Capture lead with source and contact data | Sales | — | Name + contact required; duplicate detection | Lead status New | Must | BR-FR-007 |
| SRS-FR-013 | Update lead status | New → Contacted → Qualified / Disqualified | Sales | Lead exists | Disqualified requires reason; invalid transition rejected | Event LeadQualified when Qualified | Must | BR-FR-008 |
| SRS-FR-014 | Create opportunity | From a Qualified lead | Sales | Lead Qualified | Expected value ≥ 0; service interest recorded; one open opportunity per lead **TBD** | Opportunity linked to lead | Must | BR-FR-009 |
| SRS-FR-015 | Update opportunity stage | Proposed stages: Open → Proposal → Negotiation → Won / Lost | Sales | Opportunity open | Lost requires reason (**TBC**); Won requires value & service interest | Event on Won | Must | BR-FR-010 |
| SRS-FR-016 | Convert opportunity to client | Won opportunity creates client | Sales | Opportunity Won | Not already converted; duplicate client check (reuse existing) | Client with origin link; OpportunityConverted | Must | BR-FR-011 |
| SRS-FR-017 | Manage client | Update details, status Active/Inactive | Sales | Client exists | Unique client identifier **TBD** (tax/registration id?) | Client updated; audited if financial relevance | Must | BR-FR-012 |
| SRS-FR-018 | Record CRM activity | Notes/interactions on lead/opportunity/client | Sales | Record exists | Text required | Activity history | Should | BR-FR-013 |
| SRS-FR-019 | Client deletion protection | Clients with contracts/invoices cannot be deleted | System | — | BRP-05 (Proposed) | ERR-409 | Must | BR-FR-012 |

### 3.5 Contracts & Services

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-020 | Create contract | Draft contract for a client | Sales | Client Active | Start ≤ end; value ≥ 0; one client | Contract Draft | Must | BR-FR-014 |
| SRS-FR-021 | Add contracted services | Attach ≥1 service with billing basis | Sales | Contract Draft | Billing basis TBD (OQ-12) | Contract defines deliverables | Must | BR-FR-015 |
| SRS-FR-022 | Contract lifecycle | Draft → Active → Suspended → Completed / Terminated (proposed); approval step TBD (OQ-02) | Sales/Mgmt | Contract exists | Valid transitions only; terminate requires reason | ContractCreated/status event; N-12; audited | Must | BR-FR-016 |
| SRS-FR-023 | Maintain service catalog | Manage offered services | Management | — | Unique service code/name; owner **TBD** | Catalog available | Should | BR-FR-017 |
| SRS-FR-024 | Contract change audit | Value/term/status changes recorded with old/new | System | — | — | Audit record | Must | BR-FR-016, 072 |

### 3.6 Assignments & Tasks (details in §8)

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-025 | Create assignment | From a contracted service | Mgmt/Sales/Manager (**TBD**, OQ-13) | Contract Active | One accountable manager | AssignmentCreated; N-01 | Must | BR-FR-018, 019 |
| SRS-FR-026 | Assign/reassign manager | Change accountable manager | Management | Assignment exists | Manager must be Active employee with manager role | N-01/N-13; audited | Must | BR-FR-019 |
| SRS-FR-027 | Create task | Under an assignment | Manager | Assignment active | Title, priority, deadline; deadline ≥ today; deadline within assignment period **TBD** | Task To Do | Must | BR-FR-020, 021 |
| SRS-FR-028 | Assign task | Assign to employee | Manager | Task exists; employee Active | One primary assignee (BRP-04 Proposed) | TaskAssigned; N-02 | Must | BR-FR-020 |
| SRS-FR-029 | Update task status | Proposed: To Do → In Progress → (Blocked) → Completed / Cancelled | Employee/Manager | Task assigned | Only assignee/manager; invalid transition rejected; completion rule on deliverable **TBD** | N-03, N-06; TaskCompleted | Must | BR-FR-022 |
| SRS-FR-030 | Workload view | Count/status of tasks per employee | Manager | — | Scope: own team | Query result | Should | BR-FR-023 |
| SRS-FR-031 | Assignment progress | Derived from task statuses | System | — | Calculation rule **TBD** (count vs effort-weighted) | Progress value | Must | BR-FR-024 |
| SRS-FR-032 | Complete assignment | Close when all tasks Completed/Cancelled | Manager | Tasks done | At least one completed task | AssignmentCompleted; flag billable-ready | Must | BR-FR-025 |

### 3.7 Documents (details in §9) & Timesheets

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-033 | Upload document | Attach file to a business entity | Employee/Manager/Finance | Entity exists, user has access | File validation (§9) | Document with metadata | Must | BR-FR-026 |
| SRS-FR-034 | Download/view document | Retrieve file | Authorized user | Document exists | Access follows parent entity authorization | File stream; denied → 403 | Must | BR-FR-027 |
| SRS-FR-035 | Record timesheet entry | Time against task/assignment | Employee | Task assigned to user; applicable per OQ-03 | Hours > 0; max per day **TBD**; no future date | Entry Draft/Submitted | Should | BR-FR-028 |
| SRS-FR-036 | Review timesheet | Approve/reject | Manager | Entry submitted | Approval workflow **TBD** (OQ-02) | Approved entry usable for billing | Could | BR-FR-029 |

### 3.8 Invoices & Payments (details in §§10–11)

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-037 | Create invoice | Draft invoice with lines | Finance | Client & contract/service reference | ≥1 line; amounts ≥ 0 | Invoice Draft; InvoiceCreated; N-07 | Must | BR-FR-030 |
| SRS-FR-038 | Calculate invoice total | Subtotal + Tax − Discount = Total (BRU-02) | System | Lines exist | Total ≥ 0; discount ≤ subtotal + tax | Total computed by backend only | Must | BR-FR-031 |
| SRS-FR-039 | Issue invoice | Draft → Issued | Finance | Draft valid | Due date ≥ issue date | Locked for edits (BRP-07); journal entry per policy (OQ-11) | Must | BR-FR-032 |
| SRS-FR-040 | Invoice status | Draft, Issued, Partially Paid, Paid, Overdue, Cancelled | System | — | Derived from payments & due date | Status consistent | Must | BR-FR-032, 036 |
| SRS-FR-041 | Cancel/credit invoice | Correct issued invoice | Finance | Issued | Reason required; cannot cancel if payments exist without reversal (**TBD**) | Traceable correction | Should | BR-FR-037 |
| SRS-FR-042 | Record payment | Payment against invoice | Finance | Invoice Issued/Partially Paid/Overdue | Amount > 0; ≤ remaining balance (BRP-06 Proposed; overpayment **TBD**, OQ) | PaymentReceived; balance & status updated; N-08/09 | Must | BR-FR-033, 034 |
| SRS-FR-043 | Remaining balance | Total − Σ payments (BRU-03) | System | — | Never negative unless overpayment policy allows | Value in invoice responses | Must | BR-FR-035 |
| SRS-FR-044 | Overdue detection | Mark past-due unpaid invoices Overdue | System (scheduled) | Due date set | Remaining > 0 | N-10 | Must | BR-FR-036 |
| SRS-FR-045 | Reverse payment | Correct erroneous payment | Finance | Payment exists | Reversal creates counter-record, no deletion; reason | Balance restored; accounting reversal; audited | Should | BR-FR-037, 046 |

### 3.9 Expenses

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-046 | Record expense | Create expense | Finance (others TBD) | Category exists | Amount > 0; date not future; category required | ExpenseRecorded | Must | BR-FR-038 |
| SRS-FR-047 | Categorize expense | Assign category | Finance | — | Category from managed list | Category on expense | Must | BR-FR-039 |
| SRS-FR-048 | Link expense context | Optional contract/assignment/department link | Finance | — | Linked entity must exist | Context association | Should | BR-FR-040 |
| SRS-FR-049 | Expense status | Proposed: Recorded → Approved / Rejected (approval **TBD**) | Finance/Mgmt | — | — | Status tracked | Should | BR-FR-041 |
| SRS-FR-050 | Supporting document | Attach receipt via Documents | Finance | — | §9 | Linked document | Should | BR-FR-038 |

### 3.10 Accounting (details in §§13–15)

| ID | Name | Description | Actor | Pre | Rules | Result | Pri | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SRS-FR-051 | Manage chart of accounts | Create/update/deactivate accounts | Finance | — | Unique code; account type valid; deactivate only if no open use | Account list | Must | BR-FR-042 |
| SRS-FR-052 | Create journal entry | Draft entry with lines | Finance/System | Accounts active | ≥2 lines; each line debit XOR credit > 0 | Entry Draft | Must | BR-FR-043 |
| SRS-FR-053 | Validate balance | Σ debit = Σ credit (BRU-01) | System | — | Exact match | Unbalanced → ERR-422 | Must | BR-FR-044 |
| SRS-FR-054 | Post journal entry | Draft → Posted | Finance/System | Balanced, accounts active | Period open if periods are used (**TBD**) | JournalEntryPosted; ledger updated; audited | Must | BR-FR-045 |
| SRS-FR-055 | Protect posted entries | No edit/delete after posting; use reversal | System | — | **TBD / Proposed** (BRP-01, OQ-10) | Rejected edit → ERR-409 | Must (Proposed) | BR-FR-046 |
| SRS-FR-056 | General ledger view | Movements per account over a period | Finance | — | Posted only | Ledger lines | Must | BR-FR-047 |
| SRS-FR-057 | Account balances | Balance per account at a date | Finance/Mgmt | — | Posted only | Balance | Must | BR-FR-048 |
| SRS-FR-058 | Trial balance | All account balances; total debit = credit | Finance | — | Posted only | Balanced list; mismatch flagged | Must | BR-FR-049 |
| SRS-FR-059 | Source traceability | Navigate ledger/journal → source transaction | Finance/Mgmt | — | Source reference stored | Drill-down | Must | BR-FR-050 |

### 3.11 Financial Reports and Dashboards (details in §§16–17)

| ID | Name | Actor | Source | Pri | BRD |
| --- | --- | --- | --- | --- | --- |
| SRS-FR-060 | Revenue report | Mgmt/Finance | Posted accounting data | Must | BR-FR-051 |
| SRS-FR-061 | Expense report | Mgmt/Finance | Posted accounting data | Must | BR-FR-052 |
| SRS-FR-062 | Profit & Loss | Mgmt/Finance | Posted accounting data | Must | BR-FR-053 |
| SRS-FR-063 | Accounts Receivable (+aging) | Finance | Invoices/payments reconciled with ledger | Must | BR-FR-054 |
| SRS-FR-064 | Accounts Payable | Finance | **TBD** (OQ-15) | Should | BR-FR-055 |
| SRS-FR-065 | Cash Flow | Mgmt/Finance | Payments/expenses via ledger | Should | BR-FR-056 |
| SRS-FR-066 | Trial Balance report | Finance | Ledger | Must | BR-FR-057 |
| SRS-FR-067 | Financial KPIs | Mgmt | Calculated backend | Must | BR-FR-058 |
| SRS-FR-068 | Operational KPIs | Mgmt/Manager | Operational data | Should | BR-FR-059 |
| SRS-FR-069 | Role dashboards | All | See §17 | Must/Should | BR-FR-060 |
| SRS-FR-070 | Employee/task performance | Manager | Task/timesheet data | Could | BR-FR-061 |

### 3.12 AI (details in §22)

| ID | Name | Pri | BRD |
| --- | --- | --- | --- |
| SRS-FR-071 | Financial Analysis | Must | BR-FR-062 |
| SRS-FR-072 | Expense Anomaly Detection | Should | BR-FR-063 |
| SRS-FR-073 | Cash Flow Forecasting | Should | BR-FR-064 |
| SRS-FR-074 | Financial Report Summarization | Should | BR-FR-065 |
| SRS-FR-075 | AI authorization enforcement | Must | BR-FR-066 |
| SRS-FR-076 | AI numeric integrity | Must | BR-FR-067 |

### 3.13 Notifications, Real-Time, Events, Audit (details in §§18, 20, 21)

| ID | Name | Pri | BRD |
| --- | --- | --- | --- |
| SRS-FR-077 | Real-time notification delivery | Must | BR-FR-068 |
| SRS-FR-078 | Notification persistence & history (read/unread) | Should | BR-FR-069 |
| SRS-FR-079 | Notification preferences | Could (**TBD**, OQ-04) | BR-FR-070 |
| SRS-FR-080 | Business event handling | Must | BR-FR-071 |
| SRS-FR-081 | Audit recording | Must | BR-FR-072 |
| SRS-FR-082 | Audit review | Must | BR-FR-073 |
| SRS-FR-083 | Background processing | Should | BR-FR-074 |
| SRS-FR-084 | Dashboard live refresh | Could | BR-FR-075 |
| SRS-FR-085 | Internal chat | Won't (this release) | BR-FR-076 |

### 3.14 Detailed Flows for Critical Requirements

**SRS-FR-016 Convert Opportunity to Client**

- *Main flow:* 1) Sales requests conversion. 2) System verifies authorization and opportunity is Won. 3) System checks for an existing matching client. 4) Creates client with link to opportunity. 5) Marks opportunity converted. 6) Raises OpportunityConverted and ClientCreated. 7) Audit and notification as configured.
- *Alternative:* Matching client found → user chooses to link to existing client instead of creating (no duplicate).
- *Errors:* Opportunity not Won (ERR-422); already converted (ERR-409); unauthorized (ERR-403).

**SRS-FR-039 / 042 Issue Invoice and Record Payment**

- *Main flow (payment):* 1) Finance submits payment (invoice, amount, date, method, reference, idempotency key). 2) Authorization check. 3) Load invoice and current balance within a transaction. 4) Validate invoice state and amount ≤ remaining balance. 5) Persist payment. 6) Recompute balance and status. 7) Create/post journal entry per accounting policy (OQ-11). 8) Persist audit record. 9) Commit atomically. 10) After commit: raise PaymentReceived → notifications.
- *Alternative:* Duplicate idempotency key → return original result. Payment fully settles invoice → status Paid.
- *Errors:* Invoice Draft/Cancelled/Paid (ERR-422); amount ≤ 0 (ERR-400); exceeds balance (ERR-422, or accepted per overpayment policy **TBD**); concurrent change (ERR-409, retry).

**SRS-FR-054 Post Journal Entry**

- *Main flow:* 1) Entry in Draft with ≥2 lines. 2) System verifies Σ debit = Σ credit, accounts active, amounts positive, period open (if periods exist). 3) Posting changes state to Posted atomically with ledger effect and audit. 4) JournalEntryPosted raised.
- *Errors:* Unbalanced (ERR-422); inactive account; already posted; closed period (**TBD**).

**SRS-FR-028 Assign Task**

- *Main flow:* Manager selects task and employee → system validates employee Active and manager owns the assignment → persists → TaskAssigned → real-time notification N-02 to employee.
- *Alternative:* Reassignment → previous assignee notified (**TBD**).
- *Errors:* Employee inactive (ERR-422); manager not responsible (ERR-403).

---

## 4. Authentication

| ID | Requirement |
| --- | --- |
| SRS-AUTH-001 | Users authenticate with a credential pair (identifier + password) via ASP.NET Identity; no self-registration. Accounts are created by Admin (BRD: Admin manages user accounts). *Customer registration — not applicable (OQ-01).* |
| SRS-AUTH-002 | Successful login returns a short-lived **access token** (JWT) and a **refresh token**. |
| SRS-AUTH-003 | Access token lifetime and refresh token lifetime: **TBD — Requires Architectural/Product Decision** (Recommendation: short access lifetime, longer rotating refresh lifetime). |
| SRS-AUTH-004 | Refresh tokens are single-use and rotated; reuse of a revoked token invalidates the token family (Recommendation). |
| SRS-AUTH-005 | Logout revokes the current refresh token. Admin deactivation, role change, or password reset revokes all refresh tokens for that user; access token remains valid until expiry unless a revocation check is adopted (**TBD**). |
| SRS-AUTH-006 | Password policy (length, complexity, expiry), reset mechanism (needs email/SMS — not defined), and forced change on first login are **TBD**. |
| SRS-AUTH-007 | Account statuses: Active, Inactive (deactivated), Locked (temporary, after repeated failures). Inactive/Locked users cannot sign in. |
| SRS-AUTH-008 | Failed login handling: generic error message (no indication whether identifier exists), failed-attempt counting, temporary lockout threshold **TBD**. |
| SRS-AUTH-009 | Security events audited: login success/failure, lockout, logout, token reuse, password change. |
| SRS-AUTH-010 | Access token contains identity and role claims; fine-grained permissions are evaluated server-side from the authoritative store (Recommendation) so that permission changes take effect without waiting for token expiry. |
| SRS-AUTH-011 | Real-time connections authenticate with the same access token; connection is closed/refreshed upon expiry (see §18). |

**Authentication vs Authorization:** Authentication establishes *who the user is*; authorization decides *what that user may do and see*. Every request is authenticated first, then authorized.

---

## 5. Authorization

| ID | Requirement |
| --- | --- |
| SRS-AUTHZ-001 | **Role-based access:** every user has ≥1 role (multi-role **TBD**, OQ-14). |
| SRS-AUTHZ-002 | **Permission-based access:** operations are protected by named permissions assigned to roles. Permission catalog and role mapping: **TBD Permission Matrix** (below). |
| SRS-AUTHZ-003 | **Resource/data ownership:** Employee sees own tasks/timesheets; Manager sees assignments and tasks they are responsible for; Sales ownership of CRM records **TBD**. |
| SRS-AUTHZ-004 | **Department-based access:** required only if the BRD later scopes HR/Manager visibility by department — **TBD**. |
| SRS-AUTHZ-005 | **Financial data protection:** invoices, payments, expenses, accounting, and financial reports accessible only to Finance and Management (**TBC**); Manager/Sales access to invoice status related to their clients/assignments **TBD**. |
| SRS-AUTHZ-006 | **AI data scope:** AI requests run under the requesting user's authorization; context built only from data that user may read (§22). |
| SRS-AUTHZ-007 | Authorization is checked at the application layer on every command and query, not only at the API boundary. |
| SRS-AUTHZ-008 | Authorization failures return 401 (unauthenticated) or 403 (authenticated but forbidden); resource existence is not leaked where inappropriate (may return 404 for out-of-scope resources — Recommendation). |
| SRS-AUTHZ-009 | Sensitive operations (post journal entry, record payment, cancel invoice, change permissions, change contract status, request AI analysis) require explicit permissions and are audited. |
| SRS-AUTHZ-010 | Role/permission changes are audited and notify the affected user (N-15). |

**TBD Permission Matrix** (rows = operation groups, columns = roles; cells to be filled in a product decision):

| Operation group | Admin | Mgmt | Finance | HR | Sales | Manager | Employee |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Manage users/roles/permissions | ● (BRD) | — | — | — | — | — | — |
| Employees/departments | TBD | View TBD | — | ● (BRD) | — | View TBD | — |
| Leads/opportunities/clients/contracts | — | View TBD | View TBD | — | ● (BRD) | View TBD | — |
| Assignments/tasks | — | View TBD | — | — | — | ● (BRD) | Own (BRD) |
| Documents | TBD | TBD | TBD | TBD | TBD | TBD | Own tasks |
| Timesheets | — | TBD | View TBD | — | — | Review TBD | Own |
| Invoices/payments/expenses | — | View (BRD) | ● (BRD) | — | TBD | TBD | — |
| Accounting | — | View (BRD) | ● (BRD) | — | — | — | — |
| Financial reports/KPIs | — | ● (BRD) | ● (BRD) | — | — | Operational KPIs TBD | — |
| AI analysis | — | ● (BRD) | ● (BRD) | — | — | TBD | — |
| Audit review | TBD | TBD | TBD | — | — | — | — |

Legend: ● = defined by BRD; "TBD" = not defined.

---

## 6. Organization & Employee Management

| ID | Requirement |
| --- | --- |
| SRS-ORG-001 | An **Employee** is a business person record; a **User account** is the system login. One user maps to at most one employee; an employee may exist without an account (e.g., not yet onboarded) (**TBC**). |
| SRS-ORG-002 | Each employee belongs to one department (multi-department **TBD**). |
| SRS-ORG-003 | Departments may form a hierarchy; need and depth **TBD** (BRD says "organizational structure/reporting lines"). |
| SRS-ORG-004 | Employee statuses: Active, Inactive. Inactive employees cannot receive new tasks/assignments and cannot sign in; historical records remain. |
| SRS-ORG-005 | Validations: required name, work email unique, department required; HR only edits employee master data; role assignment is done by Admin, not HR. |
| SRS-ORG-006 | Deactivating an employee with open tasks triggers a warning and reassign requirement (soft block **TBD**). |
| SRS-ORG-007 | Reporting line (employee → manager) supports manager/team scope (**TBD** if modeled as separate relationship). |
| SRS-ORG-008 | Employee changes are audited (BRD: HR data accuracy); salary/payroll data is out of scope. |

---

## 7. CRM Requirements

Proposed state models (BRD defines the principle but not all states — mark **Proposed**):

| Entity | States | Valid Transitions |
| --- | --- | --- |
| Lead | New, Contacted, Qualified, Disqualified | New→Contacted→Qualified; New/Contacted→Disqualified; Disqualified→Contacted (reopen, **TBD**) |
| Opportunity | Open, Proposal, Negotiation, Won, Lost | Forward stage moves; Open/Proposal/Negotiation→Won/Lost; Won/Lost terminal |
| Client | Active, Inactive | Active↔Inactive |
| Contract | Draft, Active, Suspended, Completed, Terminated | Draft→Active; Active→Suspended↔Active; Active→Completed/Terminated; Draft→Terminated (cancel) |
| Contracted Service | Pending, InProgress, Completed, Cancelled | Linked to assignment progress |

| ID | Requirement |
| --- | --- |
| SRS-CRM-001 | Each lead, opportunity, client, and contract has an **owner** (responsible Sales user); ownership-based visibility **TBD**. |
| SRS-CRM-002 | Conversion rules: Qualified lead → Opportunity (one-way); Won opportunity → Client; origin links retained for traceability (BRU-12). |
| SRS-CRM-003 | A contract belongs to exactly one client and contains ≥1 service; Active contract requires ≥1 service and valid dates. |
| SRS-CRM-004 | Every status transition is validated server-side, timestamped, and attributed to a user. |
| SRS-CRM-005 | Duplicate prevention for clients on identifying attributes (**TBD** which attributes). |
| SRS-CRM-006 | Contract value/terms changes after activation require audit and (if approval exists) re-approval (**TBD**). |
| SRS-CRM-007 | Service is a catalog item; a *contracted service* is the instance on a contract with price/billing basis (**TBD**, OQ-12). |

---

## 8. Operations Requirements

**Flow:** Contracted Service → Assignment → Manager → Employee → Task → Document → Timesheet → Completion.

| ID | Requirement |
| --- | --- |
| SRS-OPS-001 | An assignment references exactly one contracted service (grouping of services in one assignment **TBD**) and has one accountable manager. |
| SRS-OPS-002 | Assignment statuses (Proposed): Created, InProgress, OnHold, Completed, Cancelled. |
| SRS-OPS-003 | Tasks belong to exactly one assignment; have title, description, priority (proposed: Low/Medium/High/Urgent), deadline, status, assignee. |
| SRS-OPS-004 | Task status transitions (Proposed): To Do→In Progress→Completed; In Progress↔Blocked; any open→Cancelled. Completed→In Progress allowed for rework by Manager. |
| SRS-OPS-005 | Deadlines: warning events when a deadline is approaching (threshold **TBD**, e.g., configurable) and overdue event after passage (N-04, N-05). |
| SRS-OPS-006 | Workload = count/estimated effort of open tasks per employee; effort estimate attribute **TBD**. |
| SRS-OPS-007 | Progress of an assignment is derived from its tasks; method **TBD**. |
| SRS-OPS-008 | Employees may update only their own tasks; managers may update tasks within their assignments. |
| SRS-OPS-009 | Documents attach to tasks/assignments (§9); timesheets attach to tasks/assignments where applicable (OQ-03). |
| SRS-OPS-010 | Assignment completion requires all tasks Completed or Cancelled; completion raises an event that Finance may use to bill (billing trigger **TBD**, OQ-12). |
| SRS-OPS-011 | Assignments and tasks cannot be created for Suspended/Terminated contracts. |

---

## 9. Document Management

| ID | Requirement |
| --- | --- |
| SRS-DOC-001 | A document has metadata: name, type/category, size, content type, uploader, upload time, and association to one or more business entities (task, assignment, contract, client, expense; list **TBD**). |
| SRS-DOC-002 | **File storage strategy: TBD — File Storage Strategy.** Alternatives: (a) database storage — simple, transactional, poor for large files; (b) file system — simple but harder to scale/back up; (c) cloud object storage — scalable but external dependency/cost. *Recommendation:* storage abstraction in Infrastructure with metadata in the database; provider chosen later. |
| SRS-DOC-003 | Access control: document access derives from authorization on the parent entity plus explicit permission; financial documents (e.g., expense receipts) restricted to Finance/Management. |
| SRS-DOC-004 | File validation: allowed types and maximum size **TBD**; content-type verification, rejection of executable files, malware scanning **TBD**. |
| SRS-DOC-005 | Versioning: **TBD** (BRD marks as TBC). |
| SRS-DOC-006 | Document upload, download of sensitive categories, and deletion are audited; deletion is soft and restricted (**TBD** retention). |
| SRS-DOC-007 | Ownership: uploader is recorded; deletion allowed for uploader/Manager/Admin per permission (**TBD**). |

---

## 10. Invoice Requirements

| ID | Requirement |
| --- | --- |
| SRS-INV-001 | An invoice references one client and, where applicable, the originating contract and contracted service/assignment (traceability, BRU-06). |
| SRS-INV-002 | **Invoice lines** are required (≥1): description, quantity, unit price, optional link to service/timesheet/task; line amount = quantity × unit price. Whether tax/discount are per line or per invoice: **TBD** (OQ-16). |
| SRS-INV-003 | **Total = Subtotal + Tax − Discount** (BRU-02), calculated by backend; clients cannot supply Total. Tax model (rate/amount, inclusive/exclusive, multiple taxes) **TBD**. |
| SRS-INV-004 | Rounding policy and decimal precision **TBD** (OQ-16). All monetary calculations use exact decimal arithmetic. |
| SRS-INV-005 | Constraints: Subtotal ≥ 0, Tax ≥ 0, Discount ≥ 0, Discount ≤ Subtotal + Tax, Total ≥ 0. |
| SRS-INV-006 | Statuses: Draft, Issued, PartiallyPaid, Paid, Overdue, Cancelled. Draft can be edited; Issued cannot be silently edited (BRP-07, Proposed). |
| SRS-INV-007 | Due date required at issue; Overdue = Issued/PartiallyPaid with Remaining > 0 and due date passed (BRP-08). |
| SRS-INV-008 | **Remaining Balance = Total − Σ valid payments** (BRU-03). Not independently editable. |
| SRS-INV-009 | Behavior: *Partial payment* → PartiallyPaid. *Full payment* → Paid. *Multiple payments* → cumulative. *Overpayment* → **TBD** (options: reject \[recommended default\], accept as credit/customer deposit, accept and refund). |
| SRS-INV-010 | Invoice number is unique and system generated (format **TBD**). Gaps policy **TBD**. |
| SRS-INV-011 | Invoice creation, issue, status change, cancellation, credit are audited and raise events. |
| SRS-INV-012 | Accounting impact at issue (receivable recognition) vs at payment only: **TBD** (OQ-11). |
| SRS-INV-013 | Currency: single currency assumed; **TBD** (OQ-16). |

---

## 11. Payment Requirements

| ID | Requirement |
| --- | --- |
| SRS-PAY-001 | A payment belongs to exactly one invoice; an invoice has zero or many payments. |
| SRS-PAY-002 | Attributes: amount (>0), payment date (not future, **TBC**), method (**TBD** list, e.g., cash/transfer), reference, recorded-by, status. |
| SRS-PAY-003 | Statuses: Recorded, Reversed (proposed). Reversal creates a compensating record; original is never deleted. |
| SRS-PAY-004 | Payment recording is atomic with balance/status update, accounting entry, and audit record. |
| SRS-PAY-005 | Amount validation against remaining balance (BRP-06, Proposed; overpayment policy TBD). |
| SRS-PAY-006 | Payment recording is idempotent (client-supplied idempotency key) to prevent double-recording on retry. |
| SRS-PAY-007 | Accounting impact: payment results in a journal entry (debit cash/bank, credit receivable) — exact account mapping **TBD** (OQ-11). |
| SRS-PAY-008 | Payments on Draft or Cancelled invoices are rejected. |
| SRS-PAY-009 | Concurrent payments on the same invoice must not produce incorrect balances (optimistic concurrency or equivalent, **TBD** mechanism). |

---

## 12. Expense Requirements

| ID | Requirement |
| --- | --- |
| SRS-EXP-001 | Expense attributes: amount (>0), date, category, description, recorded-by, status, optional context (contract/assignment/department), optional supporting document(s). |
| SRS-EXP-002 | Categories are managed data; initial list **TBD**. |
| SRS-EXP-003 | Statuses: Recorded, Approved, Rejected (proposed; approval needed? **TBD**, OQ-02). |
| SRS-EXP-004 | Accounting impact: expense produces a journal entry (debit expense account, credit cash/payable) when recognized — recognition point **TBD**. |
| SRS-EXP-005 | Expenses feed the Expense report, P&L, and anomaly detection input (category, amount, date, context, history). |
| SRS-EXP-006 | Expense create/update/status change is audited; edits after accounting recognition follow correction rules. |

---

## 13. Accounting Requirements

| ID | Requirement |
| --- | --- |
| SRS-ACC-001 | Accounting is the **single trusted source of financial truth** (BRU-04). Reports, dashboards, and AI financial figures derive from posted accounting data. |
| SRS-ACC-002 | **Chart of Accounts:** account code (unique), name, type (Asset, Liability, Equity, Revenue, Expense), optional parent, active flag. Seed chart is **TBD** (A-07). |
| SRS-ACC-003 | **Journal Entry:** date, reference, description, status (Draft, Posted, Reversed — proposed), source reference (type + id) where generated from business transactions, created-by. |
| SRS-ACC-004 | **Journal Entry Line:** account, debit amount, credit amount, optional description; exactly one of debit/credit is > 0. |
| SRS-ACC-005 | **General Ledger:** the chronological set of posted journal lines per account; derived from posted entries (not independently editable). |
| SRS-ACC-006 | **Account Balance:** derived from posted lines up to a date; materialized snapshots allowed only for performance with reconciliation (see DB doc §41). |
| SRS-ACC-007 | **Trial Balance:** for a date/period, lists balance per account; Σ debit balances = Σ credit balances; mismatches flagged as integrity incident. |
| SRS-ACC-008 | **Fiscal periods:** need for period open/close **TBD** (BRP-11, OQ-19). |
| SRS-ACC-009 | Auto-generated entries from invoices, payments, expenses reference their source transaction; manual entries allowed for Finance (**TBC**). |
| SRS-ACC-010 | **Financial flow:** Invoice → Payment → Journal Entry → Ledger → Account Balance → Trial Balance → Reports → AI. Each step consumes only the prior step's trusted output. |

---

## 14. Journal Entry Requirements

| ID | Requirement |
| --- | --- |
| SRS-JE-001 | A journal entry is valid only if **Σ debit = Σ credit** (BRU-01), ≥2 lines, all amounts positive, all accounts active. |
| SRS-JE-002 | Draft entries may be edited/deleted; Posted entries are immutable in financial content. |
| SRS-JE-003 | **Posted entries must not be directly edited or deleted; corrections via reversing/correcting entries — Proposed / TBD (BRP-01, OQ-10).** This is *not* a confirmed requirement. If confirmed, a reversal entry references the original, mirrors lines with debit/credit swapped, and both remain visible. |
| SRS-JE-004 | Posting is atomic: state change, ledger availability, balance effect, audit record succeed or fail together. |
| SRS-JE-005 | Unbalanced entries cannot be posted and are rejected with a business-rule error naming the difference. |
| SRS-JE-006 | Posting raises JournalEntryPosted (N-11 to Finance). |
| SRS-JE-007 | Posting date vs entry date and back-dating rules **TBD** (linked to fiscal periods). |
| SRS-JE-008 | Entry numbering is unique and sequential in a defined scheme (**TBD**). |

---

## 15. Financial Integrity

| ID | Requirement |
| --- | --- |
| SRS-INT-001 | Financial operations (payment, invoice issue, journal posting) execute as **atomic** units of work. |
| SRS-INT-002 | Financial calculations are performed only by trusted backend logic; client-supplied totals/balances are ignored/validated. |
| SRS-INT-003 | Invoice, payment, balance, and ledger values must remain mutually consistent; a reconciliation check (invoice balances vs receivable ledger) is available (**Recommendation**). |
| SRS-INT-004 | Trial balance consistency is verifiable at any time. |
| SRS-INT-005 | Every financial record carries a traceable source reference; no orphaned journal lines for transaction-generated entries. |
| SRS-INT-006 | Concurrency control on invoices/payments/accounts to avoid lost updates (**TBD** mechanism). |
| SRS-INT-007 | Notification or AI failures never roll back or corrupt financial operations (AC-18). |
| SRS-INT-008 | Monetary values use exact decimal types and a defined precision (**TBD**). |

---

## 16. Reporting Requirements

All reports: parameters (date range/period), authorization check, data scope, source = posted accounting data (or reconciled invoice/payment data for AR). Reports **must not** use independent formulas that conflict with accounting.

| Report | Purpose | Required Data | Filters | Result | Authorized | Calculation Source | BRD |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Revenue | Income view | Revenue accounts postings | Period, client, service, contract | Totals + breakdown | Mgmt, Finance | Ledger (revenue accounts) | BR-FR-051 |
| Expenses | Cost view | Expense accounts postings | Period, category, context | Totals + breakdown | Mgmt, Finance | Ledger (expense accounts) | BR-FR-052 |
| Profit & Loss | Profitability | Revenue − Expense | Period | Net profit | Mgmt, Finance | Ledger | BR-FR-053 |
| Accounts Receivable | Collections | Open invoices, balances, aging | As-of date, client | Outstanding, overdue buckets (buckets **TBD**) | Finance, Mgmt | Invoices/payments, reconciled to receivable account | BR-FR-054 |
| Accounts Payable | Obligations | **TBD** (supplier bills not defined, OQ-15) | — | — | Finance | TBD | BR-FR-055 |
| Cash Flow | Liquidity | Cash/bank account movements | Period | Inflow/outflow/net | Mgmt, Finance | Ledger (cash accounts); method direct/indirect **TBD** | BR-FR-056 |
| Trial Balance | Integrity | All account balances | Date/period | Balanced list | Finance | Ledger | BR-FR-057 |
| Financial KPIs | Health | Revenue, expenses, profit, overdue, collection rate, cash | Period | KPI values | Mgmt | Reports above | BR-FR-058 |
| Operational KPIs | Delivery | Task completion, on-time rate, workload, assignments | Period, manager, employee | KPI values | Mgmt, Manager (scope) | Operational data | BR-FR-059 |

Large reports may run asynchronously (§23). Export formats (PDF/Excel/CSV): **TBD**.

---

## 17. Dashboard Requirements (backend data/behavior)

| Dashboard | Data Provided | Behavior |
| --- | --- | --- |
| CEO / Management | Revenue, expenses, profit, trends over time, receivables, overdue amount, cash, operational KPIs, latest AI insights | Data from same source as reports (must match, AC-17); authorized scope |
| Finance | Invoices by status, overdue list, recent payments, outstanding balances, expenses summary, trial-balance status, flagged anomalies | Refresh on financial events (optional live refresh, Could) |
| Manager | Assignments and progress, team tasks by status, deadlines, workload per employee | Scope limited to own assignments/team |
| Employee | Own tasks, deadlines, status, recent notifications | Own data only |

Caching of dashboard data is permitted only with staleness rules that never contradict reports (**TBD**).

---

## 18. Real-Time Requirements (SignalR)

| ID | Requirement |
| --- | --- |
| SRS-RT-001 | SignalR provides real-time delivery for the notification catalog N-01…N-18 (BRD §17). |
| SRS-RT-002 | Connections require a valid access token; unauthenticated connections are rejected. |
| SRS-RT-003 | Each connection is associated with the user; users are delivered only notifications addressed to them (per-user and optional per-role/group delivery). Group membership is derived server-side, never chosen by the client. |
| SRS-RT-004 | Notification payload concept: notification type, priority, title, short message, related entity type & id, timestamp, optional action link/reference, notification id. Payload contains only data the recipient is authorized to see; no sensitive financial details beyond need (e.g., amounts may be included for Finance but not for unrelated roles). |
| SRS-RT-005 | Event → target users mapping follows BRD tables (examples: N-02 → task assignee; N-03/N-06 → assignment manager; N-09/N-10 → Finance; N-12 → Sales/Management/Finance; N-15 → affected user and Admin). Unspecified recipients are **TBD**. |
| SRS-RT-006 | **Delivery behavior:** notification is persisted first (for types requiring persistence), then pushed to connected users after the business transaction commits (no notification for rolled-back operations). |
| SRS-RT-007 | **Failure behavior:** delivery failure never fails the business operation (AC-18); failure is logged; the persisted notification remains retrievable. |
| SRS-RT-008 | **Reconnection:** clients reconnect automatically; upon reconnect, they retrieve missed notifications (unread/persisted since last seen) via the notification query. Delivery guarantee level (at-most-once push + guaranteed retrieval via persistence) is a **Recommendation**. |
| SRS-RT-009 | **Online/offline:** offline users receive persisted notifications when next online; no separate offline channel (email/SMS) in this release. |
| SRS-RT-010 | **Persistence rules:** persisted — N-01…N-15, N-17, N-18 (actionable/accountability events); transient-only (optional) — live dashboard refresh signals and typing/presence-like signals (**not in scope**). |
| SRS-RT-011 | Scalability: multi-instance backend deployment requires a shared backplane — **TBD — Requires Architectural Decision** (only if more than one instance). |
| SRS-RT-012 | Token expiry on long-lived connections handled by reconnect with fresh token. |
| SRS-RT-013 | Real-time task/status updates (Should) and dashboard refresh (Could) use the same mechanism and the same authorization rules. |
| SRS-RT-014 | Internal chat is not implemented (Won't Have this release). |

---

## 19. MediatR / CQRS Requirements

| ID | Requirement |
| --- | --- |
| SRS-CQRS-001 | The Application layer exposes **one request per business operation**, dispatched through MediatR. |
| SRS-CQRS-002 | **Commands change state; queries never change business state.** Queries may be side-effect free except for audit of sensitive reads (if adopted). |
| SRS-CQRS-003 | A consistent processing pipeline applies to every request: (1) authentication context → (2) authorization → (3) validation → (4) business logic → (5) transaction (commands) → (6) audit → (7) event publication after commit. Cross-cutting behaviors implemented as pipeline behaviors (Recommendation). |
| SRS-CQRS-004 | Read and write models share one database in this release (CQRS-style logical separation only); separate read store **TBD/not required**. |
| SRS-CQRS-005 | Commands return a result object (success/failure with error category) and identifiers; they do not return large read models. |

### Commands

| Command | Input | Validation | Authorization | Business Logic | Result | Failure Cases |
| --- | --- | --- | --- | --- | --- | --- |
| CreateClient | Name, identifiers, contact, origin opportunity (optional) | Required fields; duplicate check | Sales | Create client; link origin | Client id | Duplicate, invalid, forbidden |
| CreateContract | Client id, terms, dates, value, services | Client Active; dates; ≥1 service | Sales | Create Draft contract | Contract id | Client inactive, invalid dates |
| AssignTask | Task id, employee id | Employee Active; task open | Manager of assignment | Set assignee; raise TaskAssigned | Success | Not owner, employee inactive |
| CreateInvoice | Client, contract/service ref, lines, tax, discount, due date | Lines ≥1; amounts; discount rule | Finance | Compute totals; create Draft | Invoice id + totals | Invalid amounts, missing refs |
| RecordPayment | Invoice id, amount, date, method, reference, idempotency key | Amount > 0 and ≤ balance (BRP-06), invoice state | Finance | Atomic: payment + balance/status + journal + audit | Payment id, new balance/status | Exceeds balance, invalid state, concurrency conflict |
| RecordExpense | Amount, date, category, description, context, document | Amount > 0; category valid | Finance (TBD others) | Persist; accounting recognition per policy | Expense id | Invalid category/date |
| PostJournalEntry | Entry id | Balanced; accounts active; period open (TBD) | Finance | Post atomically; audit; raise event | Posted status | Unbalanced, already posted, closed period |

*(Additional commands follow the same pattern for lead qualification, opportunity conversion, task status update, assignment creation, contract status change, role assignment, issue/cancel invoice, reverse payment, AI analysis request.)*

### Queries

| Query | Input | Validation | Authorization / Scope | Business Logic | Result | Failure Cases |
| --- | --- | --- | --- | --- | --- | --- |
| GetClient | Client id | Exists | Sales/Mgmt/Finance per scope | Read client + related summary | Client details | Not found / forbidden |
| GetTasks | Filters (assignee, status, assignment, dates), paging | Valid filters | Employee own; Manager own assignments | Filter within scope | Page of tasks | Forbidden filter |
| GetInvoice | Invoice id | Exists | Finance/Mgmt (others TBD) | Return totals, lines, payments, remaining balance, status | Invoice details | Not found / forbidden |
| GetAccountBalance | Account id, as-of date | Valid account/date | Finance/Mgmt | Aggregate posted lines | Balance | Not found / forbidden |
| GetRevenue | Period, filters | Valid period | Mgmt/Finance | Ledger aggregation | Revenue figures | Forbidden / invalid period |
| GetProfit | Period | Valid period | Mgmt/Finance | Revenue − Expense from ledger | Profit | Same |

---

## 20. Business Events & Application Events

Events are raised **after** successful commit of the originating command. They may be implemented as domain/application events with MediatR notifications (Recommendation). Handlers must be isolated: one handler failing must not roll back the originating transaction; failures are logged and retried where appropriate.

| Event | Trigger | Meaning | Consumers | Resulting Actions | Notifications | Audit | Financial Implications |
| --- | --- | --- | --- | --- | --- | --- | --- |
| LeadQualified | Lead → Qualified | Lead can become opportunity | CRM | Enable opportunity creation | Optional to Sales lead (TBD) | Status change | None |
| OpportunityConverted | Opportunity Won → client | Sales success | CRM, Contracts | Create/link client | Sales/Mgmt (TBD) | Conversion recorded | None |
| ClientCreated | Client creation | New customer | CRM | Available for contracts | — | Yes (if financially relevant, TBD) | None directly |
| ContractCreated | Contract Draft created | Terms recorded | Contracts | — | Mgmt (TBD) | Yes | None |
| ContractStatusChanged | Contract transition | Delivery/billing eligibility changes | Operations, Billing | Block/allow assignments/billing | N-12 | Yes | May affect billing |
| AssignmentCreated | Assignment created | Delivery starts | Operations | Notify manager | N-01 | Yes | None |
| TaskAssigned | Task assignee set | Work allocated | Operations | Update workload | N-02 | Yes | None |
| TaskStatusChanged / TaskCompleted | Status change | Progress | Operations | Update assignment progress | N-03, N-06 | Status history | May mark work billable |
| AssignmentCompleted | All tasks done | Work finished | Billing | Flag billable-ready | N-13, Finance (TBD) | Yes | Enables invoicing |
| InvoiceCreated / Issued | Invoice persisted/issued | Receivable established | Accounting, Notifications | Journal entry per policy | N-07 | Yes | Revenue/receivable per OQ-11 |
| PaymentReceived | Payment recorded | Cash received | Billing, Accounting, Notifications | Update balance/status; journal entry | N-08, N-09 | Yes | Cash and receivable impact |
| InvoiceOverdue | Scheduled check | Past due | Notifications | Status → Overdue | N-10 | Status change | A/R aging impact |
| ExpenseRecorded | Expense saved | Cost incurred | Accounting, Anomaly detection | Journal entry per policy; queue anomaly check | Finance (TBD), N-18 on anomaly | Yes | Expense recognized |
| JournalEntryPosted | Posting | Ledger updated | Reporting, Notifications | Update balances; refresh caches | N-11 | Yes | Direct financial effect |
| PermissionChanged | Role/permission change | Access altered | Security, Notifications | Revoke sessions if needed | N-15 | Yes | None |

---

## 21. Audit Requirements

| ID | Requirement |
| --- | --- |
| SRS-AUD-001 | The system persists an audit record for each auditable operation: acting user, action type, entity type, entity id, timestamp, outcome, old/new values where relevant, correlation/reference id, related financial reference (e.g., journal entry/invoice id). |
| SRS-AUD-002 | **Auditable operations:** login/security events; permission and role changes; account (de)activation; contract creation/status/value/term changes; invoice create/issue/status/cancel/credit; payment record/reversal; expense record/status/category change; journal entry create/post/reverse; financial corrections; AI analysis requests; audit review (TBD). |
| SRS-AUD-003 | The audit system must answer: who, what, when, which entity, what changed, which financial transaction was affected. |
| SRS-AUD-004 | Audit writes occur in the **same transaction** as the audited financial operation; if audit cannot be written, the financial operation fails (**Recommendation**; BRD marks as TBC). |
| SRS-AUD-005 | Audit records are append-only: no update/delete through application features. |
| SRS-AUD-006 | Audit review: search/filter by user, entity, action, date range, financial reference; restricted roles (**TBD**, OQ-17). |
| SRS-AUD-007 | Sensitive values (passwords, tokens) are never stored in audit data. |
| SRS-AUD-008 | Audit framework/technique: **TBD** (not decided). |
| SRS-AUD-009 | Retention: **TBD — Business/Legal Retention Policy**. |

---

## 22. AI Requirements

### 22.1 Processing Flow

User Question → Authentication → Authorization (permission to use AI and the analysis type) → Determine User Data Scope → Retrieve Trusted Business/Financial Data → Backend KPI/Financial Calculations → Build Structured AI Context → AI Model (**TBD — AI Provider/Model**) → Response Validation → Response with facts separated from commentary.

### 22.2 General Requirements

| ID | Requirement |
| --- | --- |
| SRS-AI-001 | All financial figures presented in AI results originate from backend calculations over accounting/trusted data; the model **never** computes or invents authoritative figures. |
| SRS-AI-002 | The structured AI context includes only data the requesting user may access; no unscoped retrieval. |
| SRS-AI-003 | Output format separates **Calculated Facts** (numbers with source/period) from **AI Commentary** (explanations, recommendations), clearly labeled. |
| SRS-AI-004 | **Response validation:** every number in AI output must match a number in the supplied context (or be a clearly marked estimate/forecast); outputs failing validation are rejected or flagged; free-text numbers not in context are stripped/flagged. |
| SRS-AI-005 | **Unauthorized request:** if requested data is outside scope, AI refuses without revealing the existence or values of restricted data. |
| SRS-AI-006 | **AI failure behavior:** timeout/provider error returns a clear error; no partial/fabricated result; the underlying ERP is unaffected; user may retry; failure notification for background runs (N-17). |
| SRS-AI-007 | **Prompt-injection considerations:** user-supplied free text and data fields (e.g., descriptions, notes) are treated as untrusted data, delimited from instructions; the model has no tools/capabilities to read additional data or change state; outputs are sanitized before display. |
| SRS-AI-008 | **Sensitive data protection:** minimum necessary data is sent to the provider; unnecessary personal identifiers are excluded or pseudonymized (**TBD** policy, OQ-07); provider data-retention terms must be verified. |
| SRS-AI-009 | AI cannot write to business/financial data (read-only advisory). |
| SRS-AI-010 | AI requests are audited (user, type, scope summary, time); persistence of results is **TBD** (see DB doc §39). |

### 22.3 Capabilities

| Capability | Priority | Input | Output | Validation / Notes |
| --- | --- | --- | --- | --- |
| **Financial Analysis** (SRS-FR-071) | Must | Analysis type/question, period, authorized KPIs and report data | Facts block + commentary + recommendations | Facts checked against supplied data; limitations stated |
| **Expense Anomaly Detection** (SRS-FR-072) | Should | Expense history, categories, amounts, dates, context | Flagged expenses with reason and confidence | Detection approach **TBD** (rule/statistical/AI, OQ-08); flags are advisory; false positives reviewable; N-18 |
| **Cash Flow Forecasting** (SRS-FR-073) | Should | Historical payments, receivables/due dates, expenses | Forecast series with stated assumptions | Forecast period **TBD** (OQ-09); numeric forecast produced by a deterministic or statistical backend method where possible; AI explains (Recommendation); labeled as estimate |
| **Report Summarization** (SRS-FR-074) | Should | An authorized generated report | Short summary | No new numbers; numbers must appear in the report |

---

## 23. Background / Asynchronous Processing

| Operation | Trigger | Job State | User Experience | Notification |
| --- | --- | --- | --- | --- |
| AI analysis | User request | Queued → Running → Succeeded / Failed / Cancelled | User may continue working | N-17 |
| Report generation (large) | User request | Same | Same | N-17 |
| Cash-flow forecasting | User request / schedule (**TBD**) | Same | Same | N-17 |
| Anomaly detection | ExpenseRecorded / schedule (**TBD**) | Same | Silent | N-18 if anomalies |
| Large financial calculations | Request | Same | Same | N-17 |
| Notification processing | Event | Pending → Delivered / Failed | None | n/a |
| Overdue detection | Schedule (daily, **TBD**) | Same | None | N-10 |

| ID | Requirement |
| --- | --- |
| SRS-BG-001 | Each background job records: id, type, requesting user, parameters/scope, state, timestamps, result reference or error summary. |
| SRS-BG-002 | **Authorization context** of the requesting user is captured at submission and enforced at execution. |
| SRS-BG-003 | **Retry:** transient failures retried with limited attempts and backoff (counts **TBD**); non-transient failures fail immediately. |
| SRS-BG-004 | Jobs must be **idempotent** or guarded so that retries don't duplicate financial effects. Financial postings are never executed as best-effort background tasks; they remain synchronous/atomic. |
| SRS-BG-005 | Result persistence: result retrievable by the requester for a retention period **TBD**. |
| SRS-BG-006 | User is notified on completion/failure; user can poll job status. |
| SRS-BG-007 | Background library/hosting: **TBD** (not chosen). |

---

## 24. Validation & Error Handling

| Category | Code | When | Example |
| --- | --- | --- | --- |
| Invalid input | SRS-ERR-400 | Malformed/missing fields | Amount missing |
| Unauthenticated | SRS-ERR-401 | No/invalid token | Expired token |
| Forbidden | SRS-ERR-403 | Authenticated but not permitted/out of scope | Employee reading invoices |
| Not found | SRS-ERR-404 | Resource doesn't exist (or hidden) | Unknown client |
| Conflict / duplicate / concurrency | SRS-ERR-409 | Duplicate, stale update, protected record | Duplicate client; edit of posted entry |
| Business rule violation | SRS-ERR-422 | Rule broken | Invalid transition; payment exceeds balance; accounting imbalance |
| External service failure | SRS-ERR-502/503 | Provider unavailable | AI provider down |
| Internal error | SRS-ERR-500 | Unexpected | — |

Mapped scenarios: *Invalid input* (400), *Missing data* (400), *Unauthorized* (401), *Forbidden* (403), *Business rule violation* (422), *Duplicate data* (409), *Invalid financial transaction* (422), *Accounting imbalance* (422), *Payment exceeding allowed amount* (422), *Invalid workflow transition* (422), *External service failure* (502/503), *AI failure* (503 with AI-specific code).

| ID | Requirement |
| --- | --- |
| SRS-ERR-001 | Error responses use a uniform structure: category/code, human-readable message, field-level details, correlation id; no stack traces or sensitive data. |
| SRS-ERR-002 | Validation errors list all failing fields together. |
| SRS-ERR-003 | Multi-step financial operations leave no partial state on error. |

---

## 25. Non-Functional Requirements

| ID | Area | Requirement |
| --- | --- | --- |
| SRS-NFR-001 | Security | All traffic encrypted in transit; secrets not in source; passwords hashed by Identity; protection against common web vulnerabilities (injection, XSS, CSRF where relevant, broken access control); least privilege. |
| SRS-NFR-002 | Security | Rate limiting / brute-force protection on authentication (thresholds **TBD**). |
| SRS-NFR-003 | Performance | Routine operations, dashboards, report generation response targets: **TBD — Requires Performance/SLA Decision**. Heavy operations must run asynchronously (§23). |
| SRS-NFR-004 | Scalability | Design supports growth in users/transactions within a single company; stateless API; real-time backplane **TBD** if scaled out. |
| SRS-NFR-005 | Reliability | Business operations are all-or-nothing; failures leave consistent data; event handler/notification failure is isolated. |
| SRS-NFR-006 | Availability | Target availability **TBD — Requires Performance/SLA Decision**; backup/restore objectives (RPO/RTO) **TBD**. |
| SRS-NFR-007 | Maintainability | Clean Architecture boundaries; business rules in Domain; consistent request pipeline; automated tests for business rules (BRU-01–03 at minimum). |
| SRS-NFR-008 | Auditability | See §21. |
| SRS-NFR-009 | Data Integrity | Constraints enforced both in application and database; see Document 2. |
| SRS-NFR-010 | Financial Accuracy | Exact decimal arithmetic; defined rounding; reconciliation checks; trial balance always balances. |
| SRS-NFR-011 | Observability | Health checks; metrics for latency/error rates/job failures/notification failures; correlation ids across request, event, job, audit. |
| SRS-NFR-012 | Logging | Structured logs; no secrets or full financial payloads/PII in logs; security events logged; log retention **TBD**. |
| SRS-NFR-013 | Error Handling | See §24. |
| SRS-NFR-014 | Confidentiality | Authorization enforced across API, real-time, AI, documents, and reports. |
| SRS-NFR-015 | Time handling | Timestamps stored in UTC; display timezone **TBD**. |
| SRS-NFR-016 | Localization | Languages/locale (e.g., Arabic/English) **TBD** (not in BRD). |

---

## 26. API Requirements

| ID | Requirement |
| --- | --- |
| SRS-API-001 | **Style:** RESTful HTTP/JSON resources; business actions that are not simple CRUD (issue invoice, post entry, convert opportunity) exposed as explicit action operations. Exact endpoints defined later in the API Specification. |
| SRS-API-002 | **Request/response:** commands accept a request body and return result + identifiers; queries return read models; no entity internals leaked; DTOs separate from domain. |
| SRS-API-003 | **Validation:** structural validation at boundary; business validation in Application; all errors per §24. |
| SRS-API-004 | **Pagination:** list queries are paginated with default and maximum page size (values **TBD**); response includes total count and paging info. |
| SRS-API-005 | **Filtering/sorting/searching:** whitelisted fields only; consistent parameter conventions; full-text search needs **TBD**. |
| SRS-API-006 | **Authentication:** bearer access token on all endpoints except sign-in/refresh. |
| SRS-API-007 | **Authorization:** permission required per operation; scope applied to lists. |
| SRS-API-008 | **Versioning:** URL or header versioning (**Recommendation:** adopt from the start; mechanism **TBD**). |
| SRS-API-009 | **Idempotency:** financial commands (RecordPayment, CreateInvoice, PostJournalEntry, reversal) accept an idempotency key; repeated requests return the original outcome. |
| SRS-API-010 | **Concurrency:** updates to invoices, tasks, contracts use version/concurrency tokens; stale updates return 409. |
| SRS-API-011 | **Consistency of formats:** ISO dates (UTC), decimal money as exact strings/decimals with currency, enums as stable strings. |
| SRS-API-012 | **Real-time endpoint:** one authenticated connection endpoint for notifications. |
| SRS-API-013 | **Documentation:** machine-readable API description generated; kept in sync. |
| SRS-API-014 | **CORS/Security headers and rate limiting:** configured; values **TBD**. |

---

## 27. Traceability to BRD (SRS side)

| BRD Area | BRD IDs | SRS IDs |
| --- | --- | --- |
| Organization & Employees | BR-FR-001–002 | SRS-FR-009–011, SRS-ORG-001–008 |
| Authentication & Access | BR-FR-003–006 | SRS-FR-001–008, SRS-AUTH-*, SRS-AUTHZ-* |
| CRM | BR-FR-007–013 | SRS-FR-012–019, SRS-CRM-\* |
| Contracts & Services | BR-FR-014–017 | SRS-FR-020–024 |
| Assignments & Tasks | BR-FR-018–025 | SRS-FR-025–032, SRS-OPS-\* |
| Documents & Timesheets | BR-FR-026–029 | SRS-FR-033–036, SRS-DOC-\* |
| Invoices & Payments | BR-FR-030–037 | SRS-FR-037–045, SRS-INV-*, SRS-PAY-* |
| Expenses | BR-FR-038–041 | SRS-FR-046–050, SRS-EXP-\* |
| Accounting | BR-FR-042–050 | SRS-FR-051–059, SRS-ACC-*, SRS-JE-*, SRS-INT-\* |
| Reports & Dashboards | BR-FR-051–061 | SRS-FR-060–070, §16–17 |
| AI | BR-FR-062–067 | SRS-FR-071–076, SRS-AI-\* |
| Notifications / Events / Audit / Background | BR-FR-068–076 | SRS-FR-077–085, SRS-RT-*, §20, SRS-AUD-*, SRS-BG-\* |

---

## 28. SRS Open Technical / Product Decisions

| ID | Decision | Alternatives / Recommendation |
| --- | --- | --- |
| SRS-TBD-01 | Token lifetimes and revocation approach | Short access + rotating refresh (recommended) |
| SRS-TBD-02 | Password policy, reset mechanism | Needs email channel decision |
| SRS-TBD-03 | Permission catalog and role matrix | Product decision (§5) |
| SRS-TBD-04 | Data scope per role (ownership vs department) | Product decision |
| SRS-TBD-05 | File Storage Strategy | DB / file system / cloud (abstraction recommended) |
| SRS-TBD-06 | AI Provider/Model and data-sharing policy | Product/architecture |
| SRS-TBD-07 | Overpayment policy | Reject (recommended) / credit / refund |
| SRS-TBD-08 | Accounting recognition points and account mapping | OQ-11 |
| SRS-TBD-09 | Posted-entry immutability + reversal policy | Proposed (BRP-01) |
| SRS-TBD-10 | Fiscal periods and closing | OQ-19 |
| SRS-TBD-11 | Concurrency mechanism for financial records | Optimistic concurrency (recommended) |
| SRS-TBD-12 | Background processing hosting/library | Not decided |
| SRS-TBD-13 | Real-time backplane for multi-instance | Only if scaled out |
| SRS-TBD-14 | Performance/SLA targets | Requires SLA decision |
| SRS-TBD-15 | Approval workflows (contracts, expenses, timesheets) | OQ-02 |
| SRS-TBD-16 | Audit framework, retention, and reviewer roles | OQ-17 |
| SRS-TBD-17 | Currency, tax model, rounding | OQ-16 |
| SRS-TBD-18 | Localization/time zone | Not in BRD |

---

## 29. SRS Consistency Check

1. BRD functional requirements BR-FR-001–076 each map to ≥1 SRS requirement (§27).
2. Each SRS requirement references a BRD item or is a necessary technical consequence (e.g., idempotency, concurrency) flagged as Recommendation/TBD.
3. Accounting remains the source of truth (SRS-ACC-001); reports consume ledger/reconciled data (§16).
4. AI is read-only and numerically constrained (SRS-AI-001, 004, 009).
5. Real-time requirements map to N-01…N-18 (§18); chat remains Won't Have.
6. MediatR/CQRS supports defined commands/queries (§19).
7. Audit covers financial operations (SRS-AUD-002).
8. Authorization protects financial and AI data (SRS-AUTHZ-005/006; SRS-AI-002).
9. Proposed rules (BRP-01, etc.) remain marked Proposed/TBD; no silent promotions.
10. No code, SQL, or ERD included.