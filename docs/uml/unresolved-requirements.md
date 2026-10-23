# FINORA UML Diagrams — Unresolved Requirements & Conflict Register

| Document Metadata | Value |
| :--- | :--- |
| **Project Name** | FINORA — AI-Powered Financial ERP System (Graduation Project) |
| **Document Purpose** | Comprehensive Catalog of Conflicts, Open Decisions & Unresolved Specifications Affecting UML Diagrams |
| **Date** | October 23, 2026 |
| **Baseline Standards** | Consistency and Gap Register v1.0, System Design v1.0, SRS v1.0, DB Spec v1.0, API Spec v1.0 |
| **Author** | Senior Software Architect & UML Engineer |

---

## 1. Executive Summary

This register documents every contradictory requirement, open architectural question, unspecified transaction behavior, and missing data relationship discovered during the reverse-engineering audit and UML modeling phases. 

In strict adherence to architectural engineering principles, **no open question has been silently invented or resolved**. Each item records the competing sources, the impact on UML diagrams, and the authoritative recommendation adopted from the project's **Consistency and Gap Register (`Documentation/01-Requirements/Consistency and Gap Register.md`)**.

---

## 2. Inconsistencies & Unresolved Requirements Catalog

### 2.1 Schema & Data Relationship Inconsistencies

#### UR-01: Invoice Header vs Line Item Operational Links
* **Issue:** API Specification (E117) mandates that the `Invoice` header includes `contractedServiceId` and `assignmentId`. Conversely, the Database Requirements Specification (§3.8) and ERD (`Billing_Payments_Accounting.drawio`) link invoices to services, tasks, and timesheets solely through the child `InvoiceLine` entity.
* **Sources in Conflict:** API Spec §19 (E117) vs Database Requirements Spec §3.8 and ERD.
* **Impact on Diagrams:**
  * `class-diagrams/02-billing-and-payments.puml`
  * `sequence-diagrams/03-invoice-creation-and-posting.puml`
* **Adopted Recommendation (Gap Register CG-23, DR-07):** Added optional `ContractedServiceId` and `AssignmentId` foreign keys directly to the `Invoice` aggregate root. This accommodates high-level milestone billing while preserving line-item granularity in `InvoiceLine`.

#### UR-02: Idempotency Storage Architecture
* **Issue:** Database Requirements Specification (§3.9) places an `IdempotencyKey` attribute directly on the `Payment` table. However, System Architecture (§13) and API Specification (§9) mandate idempotency key enforcement across five critical financial commands (Invoice creation, Invoice issuance, Payment recording, Payment reversal, and Journal Entry posting).
* **Sources in Conflict:** DB Requirements Spec §3.9 vs System Architecture §13 and API Spec §9.
* **Impact on Diagrams:**
  * `class-diagrams/02-billing-and-payments.puml`
  * `class-diagrams/06-documents-notifications-and-ai.puml`
  * `sequence-diagrams/04-payment-processing.puml`
* **Adopted Recommendation (Gap Register CG-07, CG-25):** Created a dedicated, platform-level `IdempotencyRecord` table in `06-documents-notifications-and-ai.puml` containing `IdempotencyKey`, `OperationName`, `UserId`, `RequestHash`, `StatusCode`, and `ResponsePayload`. Preserved `IdempotencyKey` on `Payment` only as an audit reference.

#### UR-03: Document and CRM Polymorphic Linking
* **Issue:** The API Specification uses generic polymorphic parameters (`targetType` + `targetId`) for document associations and CRM activities. The Database Requirements Specification marks polymorphic linking versus dedicated join tables as an open question (DM-OQ-20). Relational databases cannot enforce native foreign key referential integrity on composite polymorphic pairs.
* **Sources in Conflict:** API Spec §14, §17 vs DB Requirements Spec §3.3, §3.6.
* **Impact on Diagrams:**
  * `class-diagrams/01-crm-and-contracts.puml`
  * `class-diagrams/06-documents-notifications-and-ai.puml`
* **Adopted Recommendation (Gap Register CG-26):** Modeled a single `DocumentLink` entity with `TargetType` and `TargetId`. Documented in UML notes that referential integrity must be validated in the application layer before insert.

#### UR-04: Conditional Entities Required by API Endpoints
* **Issue:** The Database Requirements Specification lists `TaskStatusHistory`, `AIResult`, and `AnomalyFlag` with dashed borders as *conditional* entities. However, the API Specification requires task status transition audit history (E098), retrievable asynchronous AI results (E193, E201), and anomaly flags on the dashboard (E181).
* **Sources in Conflict:** DB Requirements Spec §3.5, §3.15 vs API Spec E098, E181, E193, E201.
* **Impact on Diagrams:**
  * `class-diagrams/04-operations-and-timesheets.puml`
  * `class-diagrams/06-documents-notifications-and-ai.puml`
  * `sequence-diagrams/07-ai-financial-analysis.puml`
* **Adopted Recommendation (Gap Register CG-24):** Elevated `TaskStatusHistory` and `AIResult` to mandatory persistent entities. `AnomalyFlag` is modeled as a persistent entity to support dashboard review workflows.

---

### 2.2 Financial & Accounting Invariants

#### UR-05: Revenue Recognition Policy & Timing
* **Issue:** Does invoice issuance immediately recognize revenue in the General Ledger (Accrual basis: Debit Accounts Receivable, Credit Revenue, Credit Tax Payable), or does revenue recognition occur only upon cash collection (Cash basis)?
* **Sources in Conflict:** SRS-INV-012, SRS-PAY-007, SRS Open Decision OQ-11, Gap Register DR-04.
* **Impact on Diagrams:**
  * `sequence-diagrams/03-invoice-creation-and-posting.puml`
  * `sequence-diagrams/04-payment-processing.puml`
  * `state-diagrams/05-invoice-lifecycle.puml`
* **Adopted Recommendation (DR-04):** Modeled the **Accrual basis** as the baseline in `03-invoice-creation-and-posting.puml`: invoice issuance posts the receivable and revenue accrual; payment collection settlements clear accounts receivable and debit cash. Explicitly marked as *Subject to Finance Stakeholder Sign-Off*.

#### UR-06: Accounting In-Transaction Event Handling vs After-Commit Events
* **Issue:** Module Architecture (§11, §25) dictates that Accounting reacts to Finance events inside the same database transaction via an in-process domain event dispatcher. System Architecture (§16.2) described after-commit event handling for accounting.
* **Sources in Conflict:** Module Architecture §11 vs System Architecture §16.2.
* **Impact on Diagrams:**
  * `sequence-diagrams/03-invoice-creation-and-posting.puml`
  * `sequence-diagrams/04-payment-processing.puml`
* **Adopted Recommendation (Gap Register CG-03):** Adopted the Module Architecture pattern. Financial domain events (`InvoiceIssuedEvent`, `PaymentRecordedEvent`) are dispatched **inside the active unit of work before commit**. An Accounting handler posts the balanced journal entry within the same ACID transaction, preventing out-of-sync financial books. After-commit events are reserved exclusively for SignalR notifications.

#### UR-07: Invoice / Payment Aggregate Root Boundary
* **Issue:** System Architecture (§7) treated `Payment` as an independent aggregate root with a foreign key to `Invoice`. Module Architecture (§26) recommended that `Invoice` act as the Aggregate Root owning the `Payments` collection.
* **Sources in Conflict:** System Architecture §7 vs Module Architecture §26.
* **Impact on Diagrams:**
  * `class-diagrams/02-billing-and-payments.puml`
  * `sequence-diagrams/04-payment-processing.puml`
* **Adopted Recommendation (Gap Register CG-04):** Modeled `Invoice` as the **Aggregate Root owning `Payments`**. This ensures that the SQL `rowversion` concurrency token on `Invoice` locks the aggregate during payment application, deterministically preventing race conditions and overpayments (BRU-03, SRS-PAY-009).

#### UR-08: General Ledger Representation
* **Issue:** Some initial documentation sections referred to "the General Ledger table", whereas Database Requirements Specification (§3.11) explicitly notes that the General Ledger is not a stored table.
* **Sources in Conflict:** BRD text vs Database Requirements Spec §3.11.
* **Impact on Diagrams:**
  * `class-diagrams/03-accounting-and-general-ledger.puml`
  * `sequence-diagrams/06-financial-report-generation.puml`
* **Adopted Recommendation:** Modeled `GeneralLedgerView` as a derived Read Model / Value Object that projects posted `JournalEntryLines` chronologically by account. No `GeneralLedger` table is created.

---

### 2.3 Operational & Commercial Workflows

#### UR-09: Lead to Opportunity Multiplicity
* **Issue:** Database Requirements Specification (§3.3, §4 R8) notes uncertainty regarding whether a `Lead` converts to exactly one `Opportunity` (`1:0..1`) or may spawn multiple opportunities over time (`1:N`).
* **Sources in Conflict:** DB Requirements Spec §3.3 vs CRM Draw.io model.
* **Impact on Diagrams:**
  * `class-diagrams/01-crm-and-contracts.puml`
  * `state-diagrams/01-lead-lifecycle.puml`
* **Adopted Recommendation:** Modeled `1:0..1` as the baseline. Once a lead is Qualified, it feeds a single primary Opportunity. Multi-opportunity support is noted as an optional future enhancement.

#### UR-10: Multi-Step Approval Workflows (Contracts, Timesheets, Expenses)
* **Issue:** BRD and SRS mention potential manager/finance approvals for large contracts, timesheets, and expenses, but leave approval chains as open questions (OQ-02).
* **Sources in Conflict:** BRD §14.2 (BRP-10) vs SRS-FR-022, 036, 049.
* **Impact on Diagrams:**
  * `state-diagrams/03-contract-lifecycle.puml`
  * `state-diagrams/04-assignment-and-task-lifecycle.puml`
* **Adopted Recommendation (Gap Register DR-12):** No multi-step approval workflow is enforced in v1. Entities use direct status fields (`Draft` $\rightarrow$ `Active`, `Submitted` $\rightarrow$ `Approved`). Multi-signature approval matrices are deferred to post-graduation releases.

#### UR-11: Timesheet Applicability
* **Issue:** Are timesheets mandatory for all services, or only time-and-materials engagements?
* **Sources in Conflict:** SRS OQ-03 vs BRD BRP-09.
* **Impact on Diagrams:**
  * `class-diagrams/04-operations-and-timesheets.puml`
  * `state-diagrams/04-assignment-and-task-lifecycle.puml`
* **Adopted Recommendation (Gap Register DR-13):** Timesheets are optional in v1 for fixed-price contracts and mandatory for time-and-materials services.

---

### 2.4 Governance & Authorization

#### UR-12: Dynamic Role Creation vs Fixed 7 Roles
* **Issue:** API Specification (E015, E017) defines endpoints for Administrators to dynamically create, update, and delete roles. However, the BRD (§8) establishes exactly seven fixed business roles around which all business processes and authorization rules are designed.
* **Sources in Conflict:** BRD §8 vs API Spec E015.
* **Impact on Diagrams:**
  * `class-diagrams/05-identity-and-organization.puml`
* **Adopted Recommendation (Gap Register CG-29):** Seed the **7 core business roles** (`Admin`, `CEO / Management`, `Finance`, `HR`, `Sales`, `Manager`, `Employee`). Endpoint E015 is flagged as disabled in v1 to prevent unauthorized role explosion.

#### UR-13: De-scoped Features Present in Code Scaffold
* **Issue:** The repository directory tree in `src/ERP.Application/Features` contains placeholder folders for `Meetings/` and `Messages/`. However, BRD §13.12 (BR-FR-076) and SRS-FR-085 explicitly classify internal chat and messaging as **Won't Have**, and `Plan.md` (DEC-05) orders the removal of these folders.
* **Sources in Conflict:** Repository folder tree vs Plan.md DEC-05 and BRD §13.12.
* **Impact on Diagrams:**
  * Omitted completely from all UML diagrams.
* **Adopted Recommendation:** `Meetings` and `Messages` are excluded from all Class, Sequence, and State diagrams.

---

## 3. Summary of Diagram Coverage & Traceability Impact

| Unresolved Requirement ID | Primary Affected Diagram | Mitigation Applied in PlantUML Code |
| :--- | :--- | :--- |
| **UR-01** (Invoice Header Links) | `02-billing-and-payments.puml` | Added optional `ContractedServiceId` and `AssignmentId` attributes with explanatory UML note. |
| **UR-02** (Idempotency Location) | `06-documents-notifications-and-ai.puml` | Created generic `IdempotencyRecord` entity; annotated payment idempotency as audit reference. |
| **UR-03** (Polymorphic Links) | `06-documents-notifications-and-ai.puml` | Modeled `DocumentLink` with explicit UML note on application-level integrity enforcement. |
| **UR-04** (Conditional Entities) | `04-operations`, `06-documents` | Modeled `TaskStatusHistory`, `AIResult`, and `AnomalyFlag` as concrete entities. |
| **UR-05** (Revenue Recognition) | `03-invoice-creation-and-posting.puml` | Illustrated Accrual basis posting at invoice issuance; annotated Finance sign-off requirement. |
| **UR-06** (In-Transaction Accounting) | `04-payment-processing.puml` | Documented synchronous in-transaction domain event dispatch before database commit. |
| **UR-07** (Invoice/Payment Aggregate) | `02-billing-and-payments.puml` | Modeled Composition from `Invoice` to `Payment` with aggregate root concurrency note. |
| **UR-08** (General Ledger View) | `03-accounting-and-general-ledger.puml` | Modeled `GeneralLedgerView` as a projected Read Model value object, not a table. |
| **UR-09** (Lead to Opp Multiplicity) | `01-crm-and-contracts.puml` | Used `1 : 0..1` multiplicity with note on future multi-opportunity support. |
| **UR-10** (Approval Chains) | `03-contract`, `04-assignment-and-task` | Avoided complex multi-party voting states; used clean status-based transitions. |
| **UR-11** (Timesheet Scope) | `04-operations-and-timesheets.puml` | Modeled optional link to task/assignment; added explanatory UML note. |
| **UR-12** (Fixed 7 Roles) | `05-identity-and-organization.puml` | Listed the 7 fixed roles in UML note; flagged dynamic role creation as disabled. |
| **UR-13** (De-scoped Folders) | All Diagrams | Excluded `Meetings` and `Messages` to prevent implementation drift. |
