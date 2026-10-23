# FINORA UML Diagrams — Source Traceability Matrix

| Document Metadata | Value |
| :--- | :--- |
| **Project Name** | FINORA — AI-Powered Financial ERP System (Graduation Project) |
| **Document Purpose** | Complete End-to-End Traceability Mapping for all 20 PlantUML Diagrams |
| **Date** | October 23, 2026 |
| **Baseline Standards** | BRD v1.0, SRS v1.0, Consistency & Gap Register v1.0, DB Spec v1.0, API Spec v1.0, Plan v2.0 |
| **Author** | Senior Software Architect & UML Engineer |

---

## 1. Class Diagrams Traceability

| Diagram File | Business Domain | Source Documents & Sections | Related ERD Entities & Relationships | Related API Endpoints | Implementation Status | Key Assumptions & Modeling Decisions |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`01-crm-and-contracts.puml`** | Commercial Pipeline & Contracting | SRS §3.4, §3.5; BRD §13.3, §13.4; DB Spec §3.3, §3.4; System Design §3.2 | `Lead`, `Opportunity`, `Client`, `CrmActivity`, `Contract`, `Service`, `ContractService` (R8..R12) | E034–E060 (CRM), E061–E082 (Contracts) | **Specified (0% code)** | Modeled `ContractService` as explicit composition entity under `Contract`. Enforces BRP-02 conversion gates. |
| **`02-billing-and-payments.puml`** | Billing, Cash Collection & Expenses | SRS §3.8, §3.9; BRD §13.7, §13.8; DB Spec §3.8..§3.10; Gap Register CG-04, CG-23 | `Invoice`, `InvoiceLine`, `Payment`, `ExpenseCategory`, `Expense` (R20..R26) | E116–E129 (Invoices), E130–E134 (Payments), E135–E145 (Expenses) | **Specified (0% code)** | Follows CG-04: `Invoice` is Aggregate Root owning `Payment` collection. Includes optional `ContractedServiceId` and `AssignmentId` on header per CG-23. |
| **`03-accounting-and-general-ledger.puml`** | Authoritative Books & General Ledger | SRS §3.10; BRD §13.9; DB Spec §3.11; Module Arch §3.8; System Design §3.5 | `Account`, `JournalEntry`, `JournalEntryLine`, `FiscalPeriod` (R27..R30) | E146–E158 (Accounts), E159–E168 (Journal Entries), E169–E178 (Ledger) | **Specified (0% code)** | General Ledger and Trial Balance modeled as read-only query models (not tables, DB §3.11). Enforces $\sum D == \sum C$ and BRP-01 immutability. |
| **`04-operations-and-timesheets.puml`** | Operational Delivery & Work Breakdown | SRS §3.6, §3.7; BRD §13.5, §13.6; DB Spec §3.5, §3.7; Gap Register CG-24 | `Assignment`, `Task`, `TaskStatusHistory`, `Timesheet` (R13..R18) | E083–E092 (Assignments), E093–E100 (Tasks), E109–E115 (Timesheets) | **Specified (0% code)** | Elevated `TaskStatusHistory` from conditional to required per CG-24 and API E098. Enforces BRP-04 (single task assignee). |
| **`05-identity-and-organization.puml`** | Authentication, Roles & Corporate Hierarchy | SRS §3.1, §3.2, §3.3; BRD §8, §13.1, §13.2; DB Spec §3.1, §3.2; Gap Register CG-29 | `User`, `Role`, `Permission`, `UserRole`, `RolePermission`, `RefreshToken`, `Department`, `Employee` (R1..R7) | E001–E005 (Auth), E006–E020 (Users/Roles), E021–E033 (Org/Employees) | **Specified (Scaffold DI in code)** | Models the 7 fixed business roles from BRD §8. Dynamic role creation disabled per CG-29. Refresh token uses cryptographic hash. |
| **`06-documents-notifications-and-ai.puml`** | Supporting Platform Capabilities & Advisory AI | SRS §3.7, §3.12, §3.13, §3.14; DB Spec §3.6, §3.13..§3.15; Gap Register CG-07, CG-25, CG-26 | `Document`, `DocumentLink`, `Notification`, `UserNotification`, `AuditLog`, `BackgroundJob`, `AIRequest`, `AIResult`, `AnomalyFlag`, `IdempotencyRecord` | E101–E108 (Documents), E184–E188 (Notifs), E189–E190 (Audit), E195–E201 (AI) | **Specified (0% code)** | Models generic `IdempotencyRecord` table (CG-07/CG-25). AI is strictly advisory and read-only. `DocumentLink` uses polymorphic target pair (CG-26). |

---

## 2. Sequence Diagrams Traceability

| Diagram File | Use Case / Workflow | Source Documents & Sections | Participating Lifecycles & Entities | Related API Endpoints | Implementation Status | Key Assumptions & Modeling Decisions |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`01-lead-to-client-conversion.puml`** | Commercial Lead Qualification & Conversion | SRS §3.4; System Design §3.2 W1, W2, §3.3; BRD BP-01..03 | `Lead`, `Opportunity`, `Client`, `AuditLog` | `POST /api/v1/opportunities/{id}/convert-to-client` (E049) | **Specified** | Models pre-conversion duplicate matching check. Shows single ACID transaction linking client and opportunity. |
| **`02-contract-to-assignment.puml`** | Contract Activation & Work Delivery Allocation | SRS §3.5, §3.6; System Design §3.2 W4, W5, §3.4; BRD BP-04, BP-05 | `Contract`, `ContractService`, `Assignment`, `Task`, SignalR | `POST /api/v1/contracts/{id}/activate` (E066), `POST /api/v1/assignments` (E084), `POST /api/v1/tasks` (E093) | **Specified** | Enforces BRP-03 (Active contract guard). Models manager notification (N-01) and employee task notification (N-02). |
| **`03-invoice-creation-and-posting.puml`** | Invoice Compilation, Issuance & Accrual Recognition | SRS §3.8, §3.10; System Design §3.1, §3.2 W8; BRD BP-07; Gap Register DR-04 | `Invoice`, `InvoiceLine`, `JournalEntry`, `JournalEntryLine`, SignalR | `POST /api/v1/invoices` (E117), `POST /api/v1/invoices/{id}/issue` (E121) | **Specified** | Models BRU-02 server-side math calculation. Models accrual revenue recognition domain event posting to GL upon issuance (DR-04). |
| **`04-payment-processing.puml`** | Cash Collection, Concurrency & In-Transaction Settlement | SRS §3.8, §3.10; System Design §3.1, §3.2 W9, §3.5; Gap Register CG-03, CG-04, CG-07 | `Invoice`, `Payment`, `JournalEntry`, `IdempotencyRecord`, `AuditLog`, SignalR | `POST /api/v1/invoices/{id}/payments` (E130) | **Specified** | Demonstrates the core atomic financial UoW: payment deduction + in-transaction GL cash posting + idempotency check + post-commit SignalR dispatch. |
| **`05-journal-entry-posting.puml`** | Manual Adjusting Journal Entry Posting & GL Verification | SRS §3.10; System Design §3.1, §3.2 W11; BRD BP-09; DB Spec §3.11 | `JournalEntry`, `JournalEntryLine`, `Account`, `AuditLog` | `POST /api/v1/journal-entries/{id}/post` (E163) | **Specified** | Enforces BRU-01 balancing invariant ($\sum D == \sum C$). Validates that all accounts are active. Enforces BRP-01 immutability. |
| **`06-financial-report-generation.puml`** | Income Statement Generation from General Ledger | SRS §3.11; System Design §3.2 W12; BRD BP-10; Module Arch §3.9 | `JournalEntryLine`, `Account`, `IncomeStatementDto` | `GET /api/v1/reports/income-statement` (E171) | **Specified** | Proves BRU-04: report figures are aggregated strictly from posted GL movements, preventing divergence between reports and books. |
| **`07-ai-financial-analysis.puml`** | Advisory AI Financial Analysis & Anti-Hallucination Gate | SRS §3.12; System Design §3.2 W13; BRD BP-11; Gap Register DEC-06 | `AIRequest`, `BackgroundJob`, `AIResult`, `IAiProvider`, SignalR | `POST /api/v1/ai/financial-analysis` (E195), `GET /api/v1/ai/results/{id}` (E201) | **Specified** | Shows asynchronous job execution. ContextBuilder extracts verified facts block. AiOutputValidator checks numbers to prevent hallucinations. |

---

## 3. State Machine Diagrams Traceability

| Diagram File | Entity Evaluated | Documented States | Terminal States | Documented Transition Guards | Implementation Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`01-lead-lifecycle.puml`** | `Lead` | `New`, `Contacted`, `Qualified`, `Disqualified` | `Qualified`, `Disqualified` | Disqualification requires text reason. Qualified is irreversible within Lead scope. | **Specified (0% code)** |
| **`02-opportunity-lifecycle.puml`** | `Opportunity` | `Open`, `Proposal`, `Negotiation`, `Won`, `Lost` | `Won`, `Lost` | Won requires ExpectedValue $\ge 0$ and ServiceInterest. Lost requires text reason. | **Specified (0% code)** |
| **`03-contract-lifecycle.puml`** | `Contract` | `Draft`, `Active`, `Suspended`, `Completed`, `Terminated` | `Completed`, `Terminated` | Activation requires $\ge 1$ ContractedService and StartDate $\le$ EndDate. Terminate requires text reason. | **Specified (0% code)** |
| **`04-assignment-and-task-lifecycle.puml`** | `Assignment` & `Task` | Assignment: `Created`, `InProgress`, `OnHold`, `Completed`, `Cancelled`<br/>Task: `ToDo`, `InProgress`, `Blocked`, `Completed`, `Cancelled` | Assignment: `Completed`, `Cancelled`<br/>Task: `Completed`, `Cancelled` | Assignment requires Active contract. Task requires Active employee. Assignment completes only when all child tasks are closed. | **Specified (0% code)** |
| **`05-invoice-lifecycle.puml`** | `Invoice` | `Draft`, `Issued`, `PartiallyPaid`, `Paid`, `Overdue`, `Cancelled` | `Paid`, `Cancelled` | Issuance requires DueDate $\ge$ IssueDate and lines $\ge 1$. Issued is immutable. Overpayment barred. Cancellation requires 0 payments. | **Specified (0% code)** |
| **`06-payment-lifecycle.puml`** | `Payment` | `Recorded`, `Reversed` | `Recorded`, `Reversed` | Recording requires payable invoice status and Amount $\le$ Balance. Reversal requires text reason and creates mirror GL entry. | **Specified (0% code)** |
| **`07-journal-entry-lifecycle.puml`** | `JournalEntry` | `Draft`, `Posted`, `Reversed` | `Posted`, `Reversed` | Posting requires $\sum D == \sum C \ge 0$, lines $\ge 2$, active accounts. Posted is strictly immutable. Corrections via reversal only. | **Specified (0% code)** |

---

## 4. Source Evidence Verification Summary

All 20 diagrams derive strictly from documented specifications:
* **0% Implemented Code:** As verified in Section 2 of the Comprehensive Architecture Audit, the repository contains 0 entity classes, 0 DbContext configurations, and 0 API controllers.
* **100% Traceable to Specifications:** Every class, attribute, state transition, and message sequence directly maps to the approved BRD, SRS, Database Requirements Specification, API Specification, and System Design.
