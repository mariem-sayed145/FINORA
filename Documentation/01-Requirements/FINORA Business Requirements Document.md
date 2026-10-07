# FINORA — AI-Powered Financial ERP System

## Business Requirements Document (BRD)

---

## 1. Document Control

| Item | Value |
| --- | --- |
| Document Title | FINORA Business Requirements Document |
| Version | 1.0 (Draft for review) |
| Date | 7 October 2026 |
| Status | Draft — pending stakeholder confirmation of items marked TBD |
| Document Type | BRD (not an SRS, not an architecture document) |
| Downstream Documents | SRS, ERD/Database Design, System Architecture, API Specification, Testing Strategy, Implementation Plan |
| Audience | Project team, product owner, supervisors, future SRS/architecture authors |

**Conventions**

- **Confirmed**: stated in the project brief.
- **Proposed / TBC**: a recommendation that still needs a decision.
- **TBD**: unknown; deliberately not decided in this document.
- Priorities use MoSCoW: Must Have / Should Have / Could Have / Won't Have.

**Revision History**

| Version | Date | Description |
| --- | --- | --- |
| 0.1 | 7 Oct 2026 | Initial structure |
| 1.0 | 7 Oct 2026 | First complete draft |

---

## 2. Executive Summary

FINORA is an integrated ERP platform for a financial services company offering **Accounting, Financial Consulting, Tax, and Audit services**. It joins the company's commercial, operational, and financial activity into one chain of connected information:

**Lead → Opportunity → Client → Contract → Service → Assignment → Manager → Employee → Task → Document / Timesheet → Invoice → Payment → Accounting → Financial Reports → Dashboard → AI Analysis**

Each stage consumes what the previous stage produced. A reported revenue figure can be traced back to the invoice, contract, client, and opportunity that generated it.

Three principles define FINORA:

1. **Integration over modules.** FINORA is one workflow, not a set of independent CRUD screens.
2. **Accounting is the source of financial truth.** Reports, dashboards, and AI consume accounting data; they never replace it.
3. **AI advises, it does not decide or invent.** AI explains and forecasts using trusted figures, within the user's authorization.

Supporting capabilities: real-time business notifications, business-event-driven workflow reactions, background processing for heavy analysis, and a full audit trail for sensitive operations.

---

## 3. Business Context

The company sells professional services. Revenue comes from contracts under which employees perform work (tasks, documents, billable time), which is invoiced, paid, and recorded in the books. Management then needs reliable reporting to steer the business.

In the current (assumed) state, these functions live in separate tools or spreadsheets: sales tracking, work allocation, billing, bookkeeping, and reporting. Consequently, information is re-entered, delayed, inconsistent, and hard to verify.

**Organizational context (assumed, TBD where noted):** a single legal entity; departments include Management, Finance, HR, Sales, and Operations/Service delivery; a single operating currency (TBD); a single company/tenant (multi-company is Future Scope).

---

## 4. Business Problem

The company needs one centralized platform to manage employees and organizational structure, user accounts, roles and permissions, leads, opportunities, clients, contracts, services, assignments, tasks, documents, timesheets, invoices, payments, expenses, accounting, financial reports, dashboards, KPIs, AI financial analysis, real-time notifications, and auditability.

| # | Problem | Consequence |
| --- | --- | --- |
| P1 | Sales, delivery, and finance information is fragmented | Duplicate entry, conflicting numbers |
| P2 | Weak link between contracts and delivered work | Unbilled or under-billed work, revenue leakage |
| P3 | Limited visibility into task progress and workload | Missed deadlines, unbalanced workload |
| P4 | Manual invoice and payment tracking | Late collection, wrong balances |
| P5 | Bookkeeping detached from operations | Errors, delayed reporting, weak traceability |
| P6 | Reports built manually | Slow, error-prone, hard to verify |
| P7 | Management lacks timely visibility | Slow, poorly informed decisions |
| P8 | Insufficient audit trail | Cannot investigate errors or demonstrate accountability |
| P9 | Manual analysis of financial patterns | Anomalies and cash-flow risks found late |

---

## 5. Business Objectives

| ID | Objective | Expected Business Value |
| --- | --- | --- |
| BO-01 | Centralize company operations | One shared source of operational data; less duplication and reconciliation effort |
| BO-02 | Connect CRM with financial operations | Every sale flows to billing without re-entry; fewer lost or unbilled engagements |
| BO-03 | Improve task and assignment management | Clear ownership, deadlines, and priorities; fewer missed deliveries |
| BO-04 | Improve employee productivity visibility | Managers see workload and progress; better allocation and fairer evaluation |
| BO-05 | Improve invoice and payment tracking | Faster collection, accurate outstanding balances, clearer receivables |
| BO-06 | Maintain financial data integrity | Trusted numbers; balanced books; reduced risk of misstatement |
| BO-07 | Improve financial reporting | Timely, consistent reports derived from accounting data |
| BO-08 | Improve management visibility | Faster, better-informed decisions through KPIs and dashboards |
| BO-09 | Provide timely notifications | People act on assignments, deadlines, payments, and exceptions when it matters |
| BO-10 | Improve auditability and traceability | Accountability, investigation support, compliance readiness |
| BO-11 | Provide AI-powered financial insights | Faster interpretation, early warnings, forecasts |
| BO-12 | Reduce manual analysis | Staff time moves from compiling to deciding |
| BO-13 | Support data-driven decision making | Decisions rest on verified, current data |

---

## 6. Project Vision

> FINORA turns a financial services company's daily work into one connected, auditable, intelligent flow — from the first sales lead to the last line of the financial report — so that management can trust the numbers and act on them in time.

**Success looks like:** a single lifecycle that can be demonstrated end to end; balanced, traceable books; role-appropriate visibility; timely notifications; and AI insights that are clearly grounded in trusted data.

---

## 7. Stakeholders

| Stakeholder | Responsibilities | Business Interests | Information Needs | Expected Benefits | Main Interactions with FINORA |
| --- | --- | --- | --- | --- | --- |
| CEO / Management | Strategy, performance, approvals | Profitability, growth, risk | KPIs, P&L, cash flow, receivables, AI insights | Fast, trusted visibility | Dashboards, reports, AI analysis |
| Finance | Billing, collection, bookkeeping, reporting | Accuracy, integrity, timely close | Invoices, payments, expenses, ledger, trial balance | Less manual work; traceable books | Invoices, payments, expenses, accounting, reports |
| HR | Employee records, organizational structure | Accurate people data | Employee and structure information | One source of employee data | Employee/organization management |
| Sales | Generate and convert business | Pipeline, conversion, client relationships | Leads, opportunities, client and contract status | Clear pipeline; smooth hand-off to delivery | CRM, contracts |
| Managers | Allocate and supervise work | On-time, quality delivery; balanced workload | Assignments, task progress, workload | Operational control | Assignments, tasks, monitoring |
| Employees | Perform assigned work | Clear instructions, fair workload | Own tasks, deadlines, documents | Clarity and fewer follow-ups | Tasks, documents, timesheets |
| System Administrators | Users, roles, permissions | Secure, correct access | Account and permission data, admin alerts | Controlled access | User/role/permission administration |
| Customers / Clients | Receive services, pay invoices | Transparency, accurate bills | Invoice and payment status (if portal exists) | Possibly self-service | **TBD** — no client-facing access in the current release (see Open Questions) |
| External AI Service/Provider | Supplies AI analysis capability | Appropriate, bounded use | Only data explicitly supplied for analysis | Defined usage | Indirect, via FINORA only |

---

## 8. User Roles & Responsibilities

These are business roles; no technical authorization matrix is defined here.

| Role | Business Responsibilities | Main Interactions |
| --- | --- | --- |
| **Admin** | Manage users, roles, permissions; system administration | Creates/deactivates accounts; assigns roles; reviews permission-related alerts. Does not, by virtue of the role, own business or financial data (**TBC**) |
| **CEO / Management** | Monitor performance; make strategic decisions | Views KPIs, financial reports, revenue, expenses, profitability; uses AI insights |
| **Finance** | Own invoicing, payments, expenses, accounting, and financial integrity | Creates invoices, records payments/expenses, reviews ledger and reports |
| **HR** | Maintain employee and organizational information | Manages employee records and structure |
| **Sales** | Manage leads, opportunities, clients, contracts | Runs CRM activities through to contract |
| **Manager** | Convert contracted services into assignments and tasks; oversee delivery | Creates assignments, allocates employees, tracks progress and workload |
| **Employee** | Execute work | Views assigned tasks, updates progress, submits documents, records time where applicable |

A person may hold more than one role (**TBC**).

---

## 9. Business Scope

**In scope (current release)** — summary; detail in Section 29 (Out of Scope) and Section 30 (Future Scope):

Organization & employees; authentication and access control; CRM (leads, opportunities, clients); contracts and services; assignments and tasks; documents; timesheets (applicability TBD); invoices; payments; expenses; accounting core (chart of accounts, journal entries, general ledger, balances, trial balance); financial reports; dashboards and KPIs; AI financial intelligence; real-time notifications; business-event reactions; audit trail; background processing of long-running business operations.

**Principles:** no unrelated modules are added (no payroll, inventory, procurement, or e-commerce).

---

## 10. Business Processes

Summary of core processes (detailed in Section 21):

| ID | Process | Output |
| --- | --- | --- |
| BP-01 | Lead management and qualification | Qualified lead |
| BP-02 | Opportunity management | Won/lost opportunity |
| BP-03 | Client onboarding (conversion) | Client record |
| BP-04 | Contract creation and service selection | Active contract with services |
| BP-05 | Assignment and task planning | Assignments and tasks |
| BP-06 | Work execution, documents, timesheets | Completed work |
| BP-07 | Invoicing | Invoice |
| BP-08 | Payment collection | Payment, balance |
| BP-09 | Accounting recognition | Journal entries, ledger |
| BP-10 | Financial reporting | Reports, KPIs |
| BP-11 | AI financial analysis | Insights, forecasts |
| BP-12 | Notification delivery | Timely awareness |
| BP-13 | Audit recording | Audit trail |
| BP-14 | Expense management | Recorded, categorized expense |

---

## 11. End-to-End Business Workflow

| Stage | Produces | Feeds Next Stage By |
| --- | --- | --- |
| **Lead** | Prospect and contact information | Qualification decision |
| **Opportunity** | Potential engagement with value and stage | Win converts into a client |
| **Client** | Verified customer identity | Becomes the party to a contract |
| **Contract** | Agreed terms, commercial value, period | Defines what services are to be delivered and billed |
| **Service** | Service type under the contract (accounting, consulting, tax, audit) | Triggers an assignment of work |
| **Assignment** | Unit of delivery responsibility | Assigned to a manager |
| **Manager** | Accountable person for delivery | Breaks work into tasks for employees |
| **Employee / Task** | Specific work items with deadline and priority | Work progress and completion |
| **Document / Timesheet** | Evidence of work and effort | Establishes billable work |
| **Invoice** | Amount owed by client | Awaits payment |
| **Payment** | Money received against invoice | Updates balance; triggers accounting |
| **Accounting** | Journal entries, ledger, balances, trial balance | Source for reports |
| **Financial Reports** | Statements and KPIs | Source for dashboards |
| **Management Dashboard** | Decision-ready view | Source for AI context |
| **AI Analysis** | Insights, anomalies, forecasts, summaries | Informs management action |

**Traceability requirement:** from any figure in a report, an authorized user can navigate back through ledger → journal entry → payment/invoice → contract/service → client → opportunity → lead (where applicable).

---

## 12. Business Areas / Modules

Template per area: Purpose, Business Need, Main Actors, Main Activities, Inputs, Outputs, Dependencies, Related Areas, Important Rules, Business Value.

### A. Organization & Employees

- **Purpose:** Maintain the company's structure and employee records.
- **Need:** Work, accountability, and access need a reliable people structure.
- **Actors:** HR, Admin, Management.
- **Activities:** Maintain departments, positions, reporting lines; create/update/deactivate employee records.
- **Inputs:** Employee and organizational information. **Outputs:** Authoritative employee directory used for assignment, tasks, timesheets.
- **Dependencies:** none upstream. **Related:** B, I, J, L.
- **Rules:** Each employee belongs to an organizational unit (TBD: exact structure); deactivated employees cannot receive new work; history is retained.
- **Value:** Correct allocation and accountability.

### B. Authentication & User Access

- **Purpose:** Ensure only authorized people use FINORA, seeing only what their role permits.
- **Need:** Financial and client data are sensitive.
- **Actors:** Admin, all users.
- **Activities:** Account creation, role assignment, permission assignment, account deactivation, sign-in/sign-out.
- **Inputs:** Employee, role definitions. **Outputs:** Authorized access context used by every other area, including AI.
- **Related:** All areas. **Rules:** Access follows role and permission; permission changes are audited; AI respects the same scope.
- **Value:** Confidentiality and compliance.

### C. CRM (overview)

- **Purpose:** Manage the commercial pipeline from first contact to signed work.
- **Need:** Prevent lost opportunities and ensure sales information flows to delivery and billing.
- **Actors:** Sales, Management. **Areas:** D, E, F, G, H.
- **Value:** Pipeline visibility, conversion, seamless hand-off.

### D. Leads

- **Purpose:** Capture potential customers. **Actors:** Sales.
- **Activities:** Create, qualify, disqualify leads; record source and notes.
- **Inputs:** Prospect information. **Outputs:** Qualified lead.
- **Rules:** A lead is either New, Contacted, Qualified, or Disqualified; only a Qualified lead may become an opportunity.
- **Value:** Focus on promising prospects.

### E. Opportunities

- **Purpose:** Track potential engagements with estimated value. **Actors:** Sales, Management.
- **Activities:** Create from qualified lead, update stage, set expected value, mark Won/Lost.
- **Outputs:** Won opportunity → client.
- **Rules:** Won requires a defined service interest and value; Lost requires a reason (**TBC**).
- **Value:** Forecast pipeline and revenue.

### F. Clients

- **Purpose:** Authoritative record of customers. **Actors:** Sales, Finance (view).
- **Activities:** Create from won opportunity, maintain details, set status.
- **Rules:** A client has a unique identity (duplicate prevention); a client with contracts or financial history cannot be deleted, only deactivated.
- **Value:** Single customer view across sales, delivery, billing.

### G. Contracts

- **Purpose:** Formalize agreed services, terms, value, and period. **Actors:** Sales, Management (approval TBD).
- **Activities:** Draft, activate, amend, suspend, complete, terminate.
- **Inputs:** Client, selected services, commercial terms. **Outputs:** Active contract driving assignments and billing.
- **Rules:** A contract belongs to exactly one client and includes at least one service; important changes are audited.
- **Value:** Single reference for what must be delivered and billed.

### H. Services

- **Purpose:** Catalog of offered services (Accounting, Consulting, Tax, Audit) and their instances in contracts. **Actors:** Sales, Management, Manager.
- **Activities:** Maintain catalog (TBD ownership); select services for a contract; track each contracted service's status.
- **Rules:** Each contracted service carries its own billing basis (e.g., fixed fee, time-based; **TBD**).
- **Value:** Links commercial promise to delivery and billing.

### I. Assignments

- **Purpose:** Hand a contracted service to a responsible manager for delivery. **Actors:** Management/Sales (assigner TBD), Manager.
- **Activities:** Create assignment, assign manager, track status, close.
- **Rules:** An assignment originates from a contracted service and has one accountable manager.
- **Value:** Clear delivery ownership.

### J. Tasks

- **Purpose:** Break assignments into executable work items. **Actors:** Manager, Employee.
- **Activities:** Create, assign to an employee, set priority/deadline, update status, complete.
- **Rules:** Every task belongs to an assignment; statuses: To Do, In Progress, Blocked (TBC), Completed, Cancelled; completion may require submitted deliverable (TBC).
- **Value:** Transparent progress and workload.

### K. Documents

- **Purpose:** Hold work evidence and deliverables linked to the business context. **Actors:** Employee, Manager, Finance.
- **Activities:** Submit, view, categorize documents linked to tasks, assignments, contracts, clients, or expenses.
- **Rules:** Documents are visible only to authorized users; document submission is auditable (TBC: versioning).
- **Value:** Proof of work, supporting documentation for billing and audit.

### L. Timesheets

- **Purpose:** Record effort against tasks/assignments where billing or productivity depends on it. **Actors:** Employee, Manager, Finance.
- **Activities:** Record, review, approve (approval workflow TBD).
- **Rules:** Applicability varies by service billing basis — **TBD** whether mandatory for all services.
- **Value:** Accurate time-based billing and productivity insight.

### M. Invoices

- **Purpose:** Bill clients for contracted/delivered work. **Actors:** Finance.
- **Activities:** Create from billable work/contract, calculate, issue, track status, cancel/credit (policy TBD).
- **Rules:** Subtotal + Tax − Discount = Total; invoice belongs to one client and references its contract/services.
- **Value:** Revenue capture and receivable tracking.

### N. Payments

- **Purpose:** Record money received against invoices. **Actors:** Finance.
- **Activities:** Record full/partial/multiple payments; update balance and status.
- **Rules:** Invoice Total − Total Payments = Remaining Balance; payments cannot exceed the remaining balance (**TBC**: overpayment policy).
- **Value:** Accurate receivables and cash visibility.

### O. Expenses

- **Purpose:** Record and classify company costs. **Actors:** Finance (recording), Employees/Managers (submission TBD).
- **Activities:** Record, categorize, link to business context (assignment/contract/department, where applicable), track status (e.g., Recorded, Approved — approval TBD).
- **Rules:** Each expense has a category, amount, date, and recorder; included in reports once recognized in accounting.
- **Value:** Profitability and cost-control visibility.

### P. Accounting

- **Purpose:** Trusted financial truth. **Actors:** Finance; Management (view).
- **Activities:** Maintain Chart of Accounts; create/post journal entries (including those arising from invoices, payments, expenses); maintain general ledger, account balances, trial balance.
- **Rules:** Total Debit = Total Credit; posted entries are not edited/deleted (**Proposed / TBC**); results traceable to source transactions.
- **Value:** Integrity and the foundation for reports and AI.

### Q. Financial Reports

- **Purpose:** Present financial position and performance. **Actors:** Finance, Management.
- **Reports:** Revenue, Expenses, Profit & Loss, Accounts Receivable, Accounts Payable, Cash Flow, Trial Balance (mandatory first-release subset TBD).
- **Rules:** Derived only from accounting data.
- **Value:** Reliable decision base.

### R. Dashboards & KPIs

- **Purpose:** Summarize health at a glance. **Actors:** CEO/Management, Finance, Managers, Employees.
- **Rules:** Each user sees only authorized metrics. **Value:** Faster decisions.

### S. AI Financial Intelligence

- **Purpose:** Explain, detect, forecast, summarize using trusted data. **Actors:** CEO/Management, Finance. See Section 16.

### T. Notifications & Real-Time Updates

- **Purpose:** Deliver timely awareness of important business events. **Actors:** All roles. See Section 17.

### U. Audit Trail & Business Traceability

- **Purpose:** Preserve who did what, when, and what changed. **Actors:** Admin, Finance, Management (access scope TBD). See Section 19.

---

## 13. Functional Business Requirements

Fields for each requirement: **ID | Name | Description | Business Objective | Primary Actor | Preconditions | Expected Outcome | Priority**

### 13.1 Organization & Employees

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-001 | Maintain organizational structure | The business shall maintain departments and reporting relationships | BO-01 | HR | HR authorized | Structure is available for assignment and reporting | Must Have |
| BR-FR-002 | Manage employee records | The business shall create, update, and deactivate employee records | BO-01 | HR | Structure exists | Authoritative employee directory; deactivated employees receive no new work | Must Have |

### 13.2 Authentication & Access

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-003 | Manage user accounts | Admin creates, deactivates, and manages user accounts linked to employees | BO-10 | Admin | Employee exists | Only authorized staff can sign in | Must Have |
| BR-FR-004 | Manage roles and permissions | Admin assigns roles and permissions governing data and operations | BO-10 | Admin | Accounts exist | Users act only within their authorization | Must Have |
| BR-FR-005 | Authorized data visibility | Every business information view shall be limited to the user's authorized scope | BO-06 | All | Signed in | Unauthorized data is never shown | Must Have |
| BR-FR-006 | Audit permission changes | Role and permission changes shall be recorded | BO-10 | Admin | BR-FR-004 | Reviewable history of access changes | Must Have |

### 13.3 CRM — Leads, Opportunities, Clients

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-007 | Create lead | Sales records a lead with source and contact information | BO-02 | Sales | — | Lead in "New" status | Must Have |
| BR-FR-008 | Qualify lead | Sales moves a lead to Qualified or Disqualified with a reason | BO-02 | Sales | Lead exists | Only qualified leads proceed | Must Have |
| BR-FR-009 | Create opportunity | A qualified lead can become an opportunity with expected value and service interest | BO-02 | Sales | Lead Qualified | Opportunity linked to originating lead | Must Have |
| BR-FR-010 | Manage opportunity stages | Sales progresses an opportunity through defined stages to Won or Lost | BO-02 | Sales | Opportunity exists | Pipeline reflects current state | Must Have |
| BR-FR-011 | Convert opportunity to client | A Won opportunity creates a client record carrying its origin | BO-02 | Sales | Opportunity Won | Client exists, traceable to opportunity | Must Have |
| BR-FR-012 | Manage client information | Maintain client details and status; prevent duplicates | BO-01 | Sales | Client exists | Single trusted client record | Must Have |
| BR-FR-013 | Record CRM activities | Record interactions/notes against leads, opportunities, clients | BO-02 | Sales | Record exists | History of engagement | Should Have |

### 13.4 Contracts & Services

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-014 | Create contract | Create a contract for a client with terms, period, and value | BO-02 | Sales | Client exists | Draft contract | Must Have |
| BR-FR-015 | Select contract services | Attach one or more services to a contract | BO-02 | Sales | Contract Draft | Contract defines deliverables and billing basis | Must Have |
| BR-FR-016 | Manage contract lifecycle | Contract moves through Draft, Active, Suspended, Completed, Terminated per rules | BO-02 | Sales/Mgmt | Contract exists | Valid state transitions only; changes audited | Must Have |
| BR-FR-017 | Maintain service catalog | Maintain the company's service offering | BO-01 | Management | — | Consistent service definitions | Should Have |

### 13.5 Assignments & Tasks

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-018 | Create assignment | Create an assignment from a contracted service on an Active contract | BO-03 | Management/Sales (TBD) | Contract Active | Assignment linked to contract/service | Must Have |
| BR-FR-019 | Assign manager | Each assignment has one accountable manager | BO-03 | Management | Assignment exists | Manager notified | Must Have |
| BR-FR-020 | Create and assign tasks | Manager creates tasks under an assignment and assigns employees | BO-03 | Manager | Assignment exists | Employee notified of new task | Must Have |
| BR-FR-021 | Set priority and deadline | Tasks carry priority and deadline | BO-03 | Manager | Task exists | Work is prioritized | Must Have |
| BR-FR-022 | Update task status | Employee/manager updates status per allowed transitions | BO-03 | Employee | Task assigned | Progress visible; manager notified | Must Have |
| BR-FR-023 | Monitor workload | Manager views each employee's workload and progress | BO-04 | Manager | Tasks exist | Informed reallocation | Should Have |
| BR-FR-024 | Track assignment progress | Assignment progress reflects its tasks | BO-03 | Manager | Tasks exist | Delivery status visible | Must Have |
| BR-FR-025 | Complete assignment | Assignment can close when its tasks are complete | BO-03 | Manager | Tasks done | Work flagged as ready for billing (where applicable) | Must Have |

### 13.6 Documents & Timesheets

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-026 | Submit documents | Employees attach work documents to tasks/assignments | BO-03 | Employee | Task exists | Evidence stored with context | Must Have |
| BR-FR-027 | Control document access | Documents are visible only to authorized users | BO-10 | System | — | Confidentiality preserved | Must Have |
| BR-FR-028 | Record timesheets | Employees record time against tasks/assignments where applicable | BO-04 | Employee | Task assigned; applicability TBD | Effort recorded | Should Have |
| BR-FR-029 | Review timesheets | Manager reviews/approves time (workflow TBD) | BO-04 | Manager | Timesheet submitted | Verified billable time | Could Have |

### 13.7 Invoices & Payments

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-030 | Create invoice | Create an invoice for billable work linked to client, contract, service | BO-05 | Finance | Billable work exists | Invoice with reference to origin | Must Have |
| BR-FR-031 | Calculate invoice total | Total = Subtotal + Tax − Discount | BO-06 | Finance | Invoice lines | Correct total | Must Have |
| BR-FR-032 | Manage invoice status | Draft, Issued, Partially Paid, Paid, Overdue, Cancelled | BO-05 | Finance | Invoice exists | Status reflects reality | Must Have |
| BR-FR-033 | Record payment | Record payment(s) against an invoice | BO-05 | Finance | Invoice Issued | Payment linked to invoice | Must Have |
| BR-FR-034 | Support multiple payments | One invoice may receive multiple payments | BO-05 | Finance | Invoice Issued | Cumulative payments tracked | Must Have |
| BR-FR-035 | Calculate remaining balance | Remaining = Total − Total Payments | BO-05 | Finance | — | Correct outstanding balance | Must Have |
| BR-FR-036 | Detect overdue invoices | Unpaid invoices past due date become Overdue | BO-05 | System | Due date defined | Finance alerted | Must Have |
| BR-FR-037 | Invoice correction | Issued invoices are corrected via cancellation/credit rather than silent edit | BO-06 | Finance | Invoice issued | Corrections traceable | Should Have (policy TBC) |

### 13.8 Expenses

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-038 | Record expense | Record an expense with amount, date, category | BO-06 | Finance | — | Expense recorded | Must Have |
| BR-FR-039 | Categorize expense | Assign categories for reporting and analysis | BO-07 | Finance | Expense exists | Expense analysis possible | Must Have |
| BR-FR-040 | Link expense to context | Optionally link to contract/assignment/department | BO-07 | Finance | Expense exists | Profitability per work item | Should Have |
| BR-FR-041 | Track expense status | Status lifecycle (e.g., Recorded, Approved, Rejected; approval TBD) | BO-06 | Finance | — | Status visible | Should Have |

### 13.9 Accounting

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-042 | Maintain chart of accounts | Define the accounts used to classify financial activity | BO-06 | Finance | — | Structured classification | Must Have |
| BR-FR-043 | Create journal entries | Record entries for business transactions (invoices, payments, expenses, manual adjustments) | BO-06 | Finance | Accounts exist | Entry captured with source reference | Must Have |
| BR-FR-044 | Enforce balanced entries | Total Debit must equal Total Credit before posting | BO-06 | Finance | Entry drafted | Unbalanced entries cannot be posted | Must Have |
| BR-FR-045 | Post journal entries | Posting updates ledger and account balances | BO-06 | Finance | Entry balanced | Ledger and balances updated | Must Have |
| BR-FR-046 | Protect posted entries | Posted entries are not edited or deleted; corrected through reversing/correcting entries | BO-06 | Finance | Entry posted | History preserved | Must Have — **Proposed / TBC** |
| BR-FR-047 | Maintain general ledger | Ledger shows all posted movements per account | BO-06 | Finance | Entries posted | Complete financial history | Must Have |
| BR-FR-048 | Provide account balances | Current balance per account | BO-07 | Finance | — | Reliable balances | Must Have |
| BR-FR-049 | Provide trial balance | Listing of account balances proving debits = credits | BO-06 | Finance | — | Integrity check | Must Have |
| BR-FR-050 | Trace financial result to source | From ledger/report item, navigate to journal entry and source transaction | BO-10 | Finance/Mgmt | — | Full traceability | Must Have |

### 13.10 Reporting & Dashboards

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-051 | Revenue report | Revenue by period, client, service | BO-07 | Mgmt/Finance | Posted data | Reliable revenue view | Must Have |
| BR-FR-052 | Expense report | Expenses by period, category, context | BO-07 | Mgmt/Finance | Posted data | Cost visibility | Must Have |
| BR-FR-053 | Profit & Loss | Revenue minus expenses for a period | BO-07 | Mgmt/Finance | Posted data | Profitability view | Must Have |
| BR-FR-054 | Accounts Receivable | Outstanding invoices and aging | BO-05 | Finance | Invoices/payments | Collection priorities | Must Have |
| BR-FR-055 | Accounts Payable | Amounts owed by the company (scope TBD) | BO-07 | Finance | Data exists | Obligation visibility | Should Have |
| BR-FR-056 | Cash Flow | Cash inflows/outflows over time | BO-07 | Mgmt/Finance | Posted data | Liquidity view | Should Have |
| BR-FR-057 | Trial Balance report | Presentable trial balance | BO-06 | Finance | — | Integrity evidence | Must Have |
| BR-FR-058 | Financial KPIs | Key financial indicators | BO-08 | Mgmt | — | At-a-glance health | Must Have |
| BR-FR-059 | Operational KPIs | Task completion, on-time rate, workload, assignment progress | BO-08 | Mgmt/Manager | — | Operations visibility | Should Have |
| BR-FR-060 | Role-specific dashboards | Dashboards for Management, Finance, Managers, Employees | BO-08 | All | — | Each role sees relevant information | Must Have (Management, Finance) / Should Have (others) |
| BR-FR-061 | Employee/task performance | View performance for authorized users | BO-04 | Manager | — | Informed management | Could Have |

### 13.11 AI Financial Intelligence

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-062 | Financial analysis | AI analyzes trusted financial data and explains trends/risks | BO-11 | Mgmt/Finance | Data available | Clear analysis separating facts from commentary | Must Have |
| BR-FR-063 | Expense anomaly detection | AI flags unusual expenses | BO-11 | Finance | Expense history | Flagged items for review | Should Have |
| BR-FR-064 | Cash flow forecasting | AI projects future cash position | BO-11 | Mgmt/Finance | Historical data | Forecast with stated assumptions | Should Have |
| BR-FR-065 | Report summarization | AI summarizes a financial report | BO-12 | Mgmt | Report exists | Concise summary | Should Have |
| BR-FR-066 | AI respects authorization | AI uses only data the requesting user may access | BO-10 | System | — | No unauthorized disclosure | Must Have |
| BR-FR-067 | AI numbers from trusted source | AI must not invent figures; numbers come from calculated data | BO-06 | System | — | Verifiable figures | Must Have |

### 13.12 Notifications, Events, Audit

| ID | Name | Description | Obj. | Actor | Preconditions | Expected Outcome | Priority |
| --- | --- | --- | --- | --- | --- | --- | --- |
| BR-FR-068 | Real-time notifications | Notify relevant users immediately on defined events (Section 17) | BO-09 | System | Event occurs | Recipient informed promptly | Must Have |
| BR-FR-069 | Notification history | Users can review past notifications and read status | BO-09 | All | — | Notifications are not lost | Should Have |
| BR-FR-070 | Notification preferences | Users control which notifications they receive | BO-09 | All | — | Reduced noise (details TBD) | Could Have |
| BR-FR-071 | Business event reactions | Defined events trigger defined reactions (Section 18) | BO-01 | System | Event occurs | Consistent follow-up | Must Have |
| BR-FR-072 | Audit trail recording | Record who/what/when/changes for sensitive operations | BO-10 | System | Operation occurs | Reviewable history | Must Have |
| BR-FR-073 | Audit review | Authorized users can search and view the audit trail | BO-10 | Admin/Finance/Mgmt | — | Investigation support | Must Have |
| BR-FR-074 | Background processing | Long-running operations run without blocking the user and notify on completion | BO-12 | System | Operation requested | User continues working | Should Have |
| BR-FR-075 | Dashboard live refresh | Dashboards update when relevant data changes | BO-08 | Mgmt | — | Current view | Could Have |
| BR-FR-076 | Internal chat | Messaging between staff | BO-09 | All | — | — | Won't Have (this release; see §14) |

---

## 14. Business Rules

### 14.1 Confirmed Business Rules

| ID | Rule |
| --- | --- |
| BRU-01 | **Journal entries must balance:** Total Debit = Total Credit. |
| BRU-02 | **Invoice total:** Subtotal + Tax − Discount = Total. |
| BRU-03 | **Remaining balance:** Invoice Total − Total Payments = Remaining Balance. |
| BRU-04 | **Accounting is the trusted source of financial truth.** Reports, dashboards, and AI use accounting/trusted calculated data. |
| BRU-05 | **Financial data integrity:** financial data must remain consistent across invoices, payments, journal entries, ledger, and reports. |
| BRU-06 | **Traceability:** financial results must be traceable to their source business transaction wherever applicable. |
| BRU-07 | **Authorized data access:** users access only data permitted by their role/permissions. |
| BRU-08 | **AI cannot invent financial numbers.** |
| BRU-09 | **AI respects user data scope** and must not expose unauthorized information. |
| BRU-10 | **AI distinguishes calculated facts from generated explanations/recommendations.** |
| BRU-11 | **Important financial operations must be auditable.** |
| BRU-12 | Business flow follows Lead → Opportunity → Client → Contract → Service → Assignment → Task → Invoice → Payment → Accounting. |

### 14.2 Proposed / To-Be-Confirmed Business Rules

| ID | Rule | Status |
| --- | --- | --- |
| BRP-01 | Posted journal entries are not directly edited or deleted; corrections use correcting/reversing transactions. | **Proposed / TBC** |
| BRP-02 | Only a Qualified lead may become an opportunity; only a Won opportunity may become a client. | Proposed / TBC |
| BRP-03 | Assignments may be created only from services on an Active contract. | Proposed / TBC |
| BRP-04 | A task belongs to exactly one assignment and has one primary assignee. | Proposed / TBC |
| BRP-05 | Clients, contracts, invoices, and payments with history are deactivated/cancelled, never deleted. | Proposed / TBC |
| BRP-06 | A payment may not exceed the remaining balance of its invoice. | Proposed / TBC |
| BRP-07 | Issued invoices are not silently edited; corrections use cancellation/credit. | Proposed / TBC |
| BRP-08 | An invoice is Overdue when unpaid/partially paid after its due date. | Proposed / TBC |
| BRP-09 | Timesheets are required only for time-based services. | TBD |
| BRP-10 | Approval is required for contracts above a value threshold / large expenses. | TBD |
| BRP-11 | Closing an accounting period locks it against new entries. | TBD |

---

## 15. Non-Functional Business Expectations

| Area | Business Expectation |
| --- | --- |
| Security | Only authenticated, authorized users access FINORA; sensitive financial and client data is protected from unauthorized disclosure or alteration. |
| Confidentiality | Financial, contract, and client information is visible only to those with a business need, including through AI and notifications. |
| Performance | Routine operations feel immediate; dashboards and reports load in a time acceptable for management use; heavy analyses do not block users. Specific targets TBD. |
| Reliability | Business operations complete correctly or not at all; no partial financial postings. |
| Availability | Available during business hours at minimum; target level TBD. |
| Scalability | Supports growth in clients, users, and transaction volume within the company; multi-company is Future Scope. |
| Maintainability | New services, report types, or notification types can be added without redesigning the business model. |
| Data consistency | Related records (invoice, payment, journal entry, report) never disagree. |
| Auditability | Important operations are recorded and retained for a period (TBD). |
| Financial integrity | Calculations are accurate, rounding policy defined (TBD), books always balance. |
| Usability | Role-appropriate, understandable information; a graduate-project demo can complete the lifecycle without assistance. |

---

## 16. AI Business Requirements

### 16.1 Principles

1. AI must not invent financial numbers.
2. Financial numbers come from trusted calculated/accounting data.
3. AI respects user authorization.
4. AI accesses only data the requesting user may access.
5. AI output must not expose unauthorized financial information.
6. AI output clearly distinguishes **calculated facts** from **generated explanations/recommendations**.
7. AI is advisory; it does not post transactions or alter financial data.

### 16.2 Capabilities

| Capability | Priority | Business Problem | Objective | Inputs | Outputs | Users | Business Value | Limitations | Security Considerations |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| **Financial Analysis** | **Must Have** | Interpreting figures is slow and requires expertise | Explain performance, trends, risks | Authorized reports, KPIs, accounting data | Narrative analysis with referenced figures, labeled recommendations | CEO/Management, Finance | Faster, better decisions | Quality depends on data completeness; explanations are interpretations, not facts | Only user-authorized data is supplied; external provider receives minimum necessary data (TBD policy) |
| **Expense Anomaly Detection** | Should Have | Unusual or erroneous expenses go unnoticed | Early flagging of suspicious items | Expense history, categories, context | List of flagged expenses with reasons | Finance, Management | Cost control, error/fraud detection | May produce false positives/negatives; flags require human review | Findings visible only to authorized users |
| **Cash Flow Forecasting** | Should Have | Liquidity risk surfaces too late | Projected inflows/outflows | Historical payments, receivables, expenses | Forecast with stated assumptions and period (period TBD) | Management, Finance | Proactive planning | Forecasts are estimates, not commitments | Only authorized aggregates used |
| **Financial Report Summarization** | Should Have | Reports are long | Concise summary of a report | A generated report | Short summary, key points | Management | Time saving | Must not alter or add figures | Respects report access rights |

### 16.3 AI Business Rules

- Every number in AI output must be traceable to trusted data or clearly marked as an estimate/forecast.
- Users can recognize which parts are facts and which are generated.
- AI requests and their outcomes are auditable (who asked, scope, when).
- Provider/model: **TBD**.

---

## 17. Real-Time Notifications & Collaboration

### 17.1 Business Capability

FINORA shall provide **real-time business notifications** so that people learn about events that need their attention without refreshing or searching. Delivery mechanism is an implementation decision for later documents.

### 17.2 Notification Catalog

**Task Events**

| ID | Trigger | Recipient | Business Reason | Information | Priority | Expected Action |
| --- | --- | --- | --- | --- | --- | --- |
| N-01 | New assignment given to a manager | Assigned manager | Delivery must start | Assignment, client, contract/service, due date | High | Plan tasks |
| N-02 | New task assigned | Employee | Work to do | Task, assignment, priority, deadline | High | Start/acknowledge |
| N-03 | Task status changes | Manager (and creator) | Visibility on progress | Task, old/new status, who | Medium | Review if needed |
| N-04 | Task deadline approaching | Employee, Manager | Avoid lateness | Task, deadline, remaining time | High | Complete or reallocate |
| N-05 | Task overdue | Employee, Manager | Escalation | Task, days late | High | Resolve |
| N-06 | Task completed | Manager | Progress/closure | Task, completer | Medium | Review/close |

**Financial Events**

| ID | Trigger | Recipient | Business Reason | Information | Priority | Expected Action |
| --- | --- | --- | --- | --- | --- | --- |
| N-07 | Invoice created | Finance (and Manager where relevant, TBD) | Awareness of billing | Invoice, client, total | Medium | Review/issue |
| N-08 | Invoice status changes | Finance | Track receivables | Invoice, new status | Medium | — |
| N-09 | Payment received | Finance (Management for large amounts, TBD) | Cash awareness | Payment, invoice, remaining balance | Medium | Confirm |
| N-10 | Invoice becomes overdue | Finance, Sales/Manager (TBD) | Collection | Invoice, client, days overdue, balance | High | Follow up |
| N-11 | Important financial operation completed (e.g., journal entry posted, period report generated) | Finance | Confirmation | Operation, reference | Low–Medium | — |

**Workflow Events**

| ID | Trigger | Recipient | Business Reason | Information | Priority | Expected Action |
| --- | --- | --- | --- | --- | --- | --- |
| N-12 | Contract status changes | Sales, Management, Finance (as relevant) | Downstream impact | Contract, new status | Medium–High | Adjust work/billing |
| N-13 | Assignment status changes | Management/Manager | Delivery oversight | Assignment, status | Medium | — |
| N-14 | Important approval requested / decision made | Approver / Requester | Unblock work (approval flows TBD) | Item, decision | High | Approve/act |

**System Events**

| ID | Trigger | Recipient | Business Reason | Information | Priority | Expected Action |
| --- | --- | --- | --- | --- | --- | --- |
| N-15 | Role/permission changed | Affected user, Admin | Security awareness | What changed | Medium | Verify |
| N-16 | Important system/admin alert | Admin | Operational safety | Alert details | High | Investigate |
| N-17 | Background operation completed/failed (AI analysis, large report) | Requesting user | Result available | Operation, result link/status | Medium | View result |
| N-18 | Anomaly flagged | Finance | Review | Expense, reason | High | Review |

### 17.3 Notification Rules

- Notifications go only to authorized recipients and contain no data the recipient could not otherwise see.
- Notifications are retained so they are not lost if the user is offline (history).
- Notification failure must not block or roll back the underlying business operation.
- Notification preferences: TBD.

### 17.4 Real-Time Collaboration Evaluation

| Capability | Business Value | Classification |
| --- | --- | --- |
| Real-time notifications | High — timely action on assignments, deadlines, payments | **Must Have** |
| Real-time task/status updates | Medium–High — shared, current view of progress | **Should Have** |
| Real-time dashboard refresh | Medium — live management view | **Could Have** |
| Internal chat | Unclear; users have other tools; not requested as a core need | **Future Scope / TBD** |
| Video/meetings | No clear business value inside an ERP | **Out of scope** |

---

## 18. Business Events & Workflow Automation

Format: **Event → Trigger → Reaction → Notification → Data/Process Affected → Expected Outcome**

| ID | Event | Business Trigger | Business Reaction | Notification | Affected Data/Process | Expected Outcome |
| --- | --- | --- | --- | --- | --- | --- |
| EV-01 | Lead qualified | Sales marks lead Qualified | Lead becomes eligible for opportunity | — (optional to Sales manager) | Lead status | Pipeline progresses |
| EV-02 | Opportunity converted (Won) | Opportunity marked Won | Client created, retaining origin | Sales, Management (TBD) | Opportunity, Client | Client ready for contract |
| EV-03 | Client created | Conversion or direct creation | Client available for contracts | — | Client records | Single customer view |
| EV-04 | Contract created | Contract drafted | Awaits services/activation | Management (TBD) | Contract | Commercial terms recorded |
| EV-05 | Contract activated / status changed | Status transition | Services available for assignment; billing eligibility updated | N-12 | Contract, Service, Assignment, Billing | Delivery and billing aligned |
| EV-06 | Assignment created | Service handed to manager | Manager designated | N-01 | Assignment | Delivery ownership clear |
| EV-07 | Task assigned | Manager assigns employee | Employee workload updated | N-02 | Task, Workload | Employee informed |
| EV-08 | Task completed | Employee completes task | Assignment progress updated; billable work possibly identified | N-06 | Task, Assignment, Billing readiness | Delivery advanced |
| EV-09 | Assignment completed | All tasks complete | Work flagged ready for invoicing (where applicable) | N-13, Finance (TBD) | Assignment, Billing | Revenue capture |
| EV-10 | Invoice created | Finance creates invoice | Receivable established; accounting recognition per policy | N-07 | Invoice, Accounting | Revenue/receivable recorded |
| EV-11 | Payment received | Finance records payment | Balance and status updated; journal entry created | N-09, N-08 | Payment, Invoice, Accounting | Accurate balance and books |
| EV-12 | Invoice overdue | Due date passes unpaid | Status set Overdue | N-10 | Invoice, A/R | Collection action |
| EV-13 | Expense recorded | Expense entered | Included in accounting and reporting; eligible for anomaly review | Finance (TBD) | Expense, Accounting | Cost captured |
| EV-14 | Journal entry posted | Entry posted | Ledger and balances updated; audit record created | N-11 | Ledger, Balances, Audit | Trusted books |
| EV-15 | Permission changed | Admin changes role/permission | Access updated; audit record | N-15 | Access, Audit | Controlled access |
| EV-16 | AI analysis completed | Background analysis finishes | Result stored/available | N-17 | AI results | User reviews insight |

---

## 19. Audit Trail & Traceability

### 19.1 Business Requirement

FINORA shall record, for important operations: **who** performed the action, **what** operation occurred, **when**, **what important data changed**, the **related financial transaction reference**, and **previous/current state** where appropriate.

### 19.2 Operations Requiring Audit

| Area | Examples |
| --- | --- |
| Financial transactions | Journal entry creation, posting, reversal |
| Invoices | Creation, issue, status change, cancellation, credit |
| Payments | Recording, reversal |
| Expenses | Recording, status change, categorization change |
| Permissions | Role assignment, permission changes, account activation/deactivation |
| Contracts | Creation, status change, amendment of value/terms |
| AI | AI analysis requests (who, scope, when) |
| Access to sensitive data | Audit review (TBD scope) |

### 19.3 Goals

Accountability; investigation; compliance; financial traceability; error analysis.

### 19.4 Rules

- Audit records cannot be altered or deleted by ordinary users.
- Audit access is limited to authorized roles (TBD: exact roles).
- Retention period: TBD.
- Business traceability links must exist along the whole lifecycle (see §11).

---

## 20. Reporting & Dashboard Requirements

### 20.1 Reports

| Report | Why Needed | Primary Users | Decisions Supported |
| --- | --- | --- | --- |
| Revenue | Understand income sources | Management, Finance | Growth, pricing, focus |
| Expenses | Understand costs | Management, Finance | Cost control |
| Profit & Loss | Profitability | Management, Finance | Strategy, budgeting |
| Accounts Receivable | What clients owe and aging | Finance, Management | Collection priorities |
| Accounts Payable | What the company owes (scope TBD) | Finance | Payment planning |
| Cash Flow | Liquidity | Management, Finance | Funding, spending |
| Trial Balance | Books balance and accounts overview | Finance | Integrity check, period close |

Mandatory first-release set: **TBD** (proposal: Revenue, Expenses, P&L, A/R, Trial Balance as Must Have).

### 20.2 KPIs

- **Financial:** total revenue, total expenses, net profit, outstanding receivables, overdue amount, collection rate, cash position.
- **Operational:** active assignments, task completion rate, on-time delivery rate, overdue tasks, employee workload.
- **Sales/CRM (Could Have):** leads, conversion rate, pipeline value, contracts signed.

### 20.3 Dashboards

| Dashboard | Information | Why | Decisions Supported |
| --- | --- | --- | --- |
| CEO / Management | Revenue, expenses, profit, receivables, cash, key operational KPIs, AI insights | Overall health | Strategy, investment, risk |
| Finance | Invoices by status, overdue, payments, expenses, trial balance status | Daily financial control | Collections, closing |
| Manager | Assignments, team tasks, deadlines, workload | Delivery control | Reallocation, escalation |
| Employee | My tasks, deadlines, notifications | Personal clarity | Prioritization |

All dashboards display only authorized data. UI design is out of BRD scope.

---

## 21. Business Workflows

### WF-01 Lead → Opportunity → Client

- **Trigger:** New potential customer identified.
- **Actors:** Sales.
- **Steps:** 1) Create lead. 2) Contact/qualify. 3) If qualified, create opportunity with expected value and service interest. 4) Progress through stages. 5) If won, convert to client.
- **Decisions:** Qualified/disqualified; Won/Lost.
- **Inputs:** Prospect info, needs, estimated value. **Outputs:** Client (or closed Lost/Disqualified record).
- **Exceptions:** Duplicate client detected → reuse existing client; Lost opportunity → reason recorded.
- **Rules:** BRP-02, duplicate prevention.
- **Notifications:** EV-02 (TBD recipients). **Audit:** Conversion to client recorded.
- **End state:** Client exists with traceable origin.

### WF-02 Client → Contract

- **Trigger:** Client agrees to engage.
- **Actors:** Sales, Management (approval TBD).
- **Steps:** 1) Create contract for client. 2) Define terms, period, value. 3) Select services. 4) Review/approve (TBD). 5) Activate.
- **Decisions:** Approval required? (TBD). **Inputs:** Client, terms, services. **Outputs:** Active contract.
- **Exceptions:** Rejection → revise; client inactive → blocked.
- **Rules:** One client per contract; at least one service.
- **Notifications:** N-12. **Audit:** Creation, activation, value/term changes.
- **End state:** Contract Active.

### WF-03 Contract → Service → Assignment

- **Trigger:** Contract activated.
- **Actors:** Management/Sales (TBD), Manager.
- **Steps:** 1) Review contracted services. 2) Create assignment per service (or group; TBD). 3) Designate manager.
- **Decisions:** Which manager; how to split services. **Inputs:** Contract, service. **Outputs:** Assignment(s).
- **Exceptions:** Contract suspended → no new assignments; manager unavailable → reassign.
- **Rules:** BRP-03. **Notifications:** N-01, N-13. **Audit:** Assignment creation/reassignment.
- **End state:** Assignment active with accountable manager.

### WF-04 Assignment → Manager → Employee → Task

- **Trigger:** Manager receives assignment.
- **Actors:** Manager, Employee.
- **Steps:** 1) Plan work. 2) Create tasks with priority/deadline. 3) Assign employees considering workload. 4) Employees acknowledge and execute.
- **Decisions:** Task breakdown, assignee, priority. **Inputs:** Assignment scope, employee availability. **Outputs:** Assigned tasks.
- **Exceptions:** Employee overloaded/unavailable → reassign; deadline infeasible → escalate.
- **Rules:** BRP-04. **Notifications:** N-02, N-04, N-05. **Audit:** Reassignments.
- **End state:** All work allocated.

### WF-05 Task → Document / Timesheet

- **Trigger:** Employee works on task.
- **Actors:** Employee, Manager.
- **Steps:** 1) Update status. 2) Submit documents. 3) Record time (where applicable). 4) Manager reviews. 5) Mark complete.
- **Decisions:** Timesheet required? (TBD); accept or request rework. **Inputs:** Work effort/deliverables. **Outputs:** Completed task, evidence, recorded time.
- **Exceptions:** Rejected deliverable → task returns to In Progress; blocked task → flagged to manager.
- **Rules:** BRP-09; document access control.
- **Notifications:** N-03, N-06. **Audit:** Document submission, status changes, timesheet approval (TBC).
- **End state:** Task Completed with evidence.

### WF-06 Completed Work → Invoice

- **Trigger:** Billable work identified (milestone reached, assignment completed, time approved, or contract billing schedule — TBD).
- **Actors:** Finance (Manager confirms completion).
- **Steps:** 1) Identify billable work. 2) Create invoice with lines, tax, discount. 3) Calculate total. 4) Review and issue.
- **Decisions:** Billing basis; tax/discount applicability. **Inputs:** Contract/service pricing, completed work, approved time. **Outputs:** Issued invoice.
- **Exceptions:** Disputed work → hold invoice; wrong invoice → cancel/credit (BRP-07).
- **Rules:** BRU-02. **Notifications:** N-07. **Audit:** Creation, issue, changes.
- **End state:** Invoice Issued and referenced to its contract/service.

### WF-07 Invoice → Payment

- **Trigger:** Client pays (fully/partially).
- **Actors:** Finance.
- **Steps:** 1) Record payment against invoice. 2) System updates remaining balance. 3) Update status (Partially Paid/Paid).
- **Decisions:** Which invoice; overpayment handling (TBD). **Inputs:** Payment amount, date, method. **Outputs:** Updated invoice balance and status.
- **Exceptions:** Overpayment; payment recorded in error → reversal; invoice overdue.
- **Rules:** BRU-03, BRP-06. **Notifications:** N-08, N-09, N-10. **Audit:** Payment recording/reversal.
- **End state:** Invoice Paid or Partially Paid with accurate balance.

### WF-08 Payment → Accounting

- **Trigger:** Payment recorded (also invoice issued and expense recorded per accounting policy).
- **Actors:** Finance.
- **Steps:** 1) Journal entry created reflecting the transaction. 2) Balance check (Debit = Credit). 3) Post. 4) Ledger and account balances updated.
- **Decisions:** Automatic vs reviewed posting (TBD); account mapping.
- **Inputs:** Source transaction, chart of accounts. **Outputs:** Posted journal entry, updated ledger.
- **Exceptions:** Unbalanced entry → rejected; error in posted entry → correcting/reversing entry (BRP-01).
- **Rules:** BRU-01, BRU-05, BRU-06. **Notifications:** N-11. **Audit:** Entry creation/posting/reversal, linked to source.
- **End state:** Books reflect the transaction.

### WF-09 Accounting → Financial Reports

- **Trigger:** User requests report or period end.
- **Actors:** Finance, Management.
- **Steps:** 1) Select report and period. 2) Report built from posted accounting data. 3) Review. 4) (Optional) trace figures to source.
- **Decisions:** Period; filters. **Inputs:** Ledger, balances. **Outputs:** Financial report.
- **Exceptions:** Large reports processed in background; trial balance mismatch → investigation.
- **Rules:** BRU-04. **Notifications:** N-17 for background reports. **Audit:** Access to sensitive reports (TBD).
- **End state:** Verified report available.

### WF-10 Financial Reports → Management Dashboard

- **Trigger:** New posted data or dashboard access.
- **Actors:** Management, Finance, Managers.
- **Steps:** 1) KPIs computed from trusted data. 2) Dashboard displays authorized view. 3) User drills down.
- **Decisions:** None (read-only). **Inputs:** Reports, KPIs, operational data. **Outputs:** Dashboard view.
- **Exceptions:** Data unavailable → clear indication, no fabricated values.
- **Rules:** BRU-04, BRU-07. **Notifications:** none required. **Audit:** none required.
- **End state:** Decision-ready view.

### WF-11 Financial Data → AI Analysis

- **Trigger:** User requests analysis, or scheduled analysis (TBD).
- **Actors:** Management, Finance.
- **Steps:** 1) User requests analysis type. 2) System determines user's authorized data scope. 3) Trusted figures calculated and supplied to AI. 4) AI produces explanation/recommendation. 5) Output separates facts from commentary. 6) User notified if processed in background.
- **Decisions:** Analysis type, period. **Inputs:** Authorized data. **Outputs:** Insight, anomalies, forecast, or summary.
- **Exceptions:** AI unavailable → user informed, no fabricated result; insufficient data → stated limitation.
- **Rules:** BRU-08, BRU-09, BRU-10. **Notifications:** N-17, N-18. **Audit:** Request recorded.
- **End state:** Analysis delivered with traceable figures.

### WF-12 Business Event → Notification

- **Trigger:** Any event in the catalog (§17, §18).
- **Actors:** System; recipients.
- **Steps:** 1) Event occurs. 2) Recipients determined by rules/role/ownership. 3) Notification created and delivered immediately if online, retained if offline. 4) Recipient acts or dismisses.
- **Decisions:** Recipient set; priority. **Inputs:** Event data. **Outputs:** Notification.
- **Exceptions:** Delivery failure → business operation unaffected; notification remains available in history.
- **Rules:** §17.3. **Audit:** Not required for routine notifications; required for security/permission notifications.
- **End state:** Recipient informed.

### WF-13 Important Financial Operation → Audit Trail

- **Trigger:** Operation listed in §19.2.
- **Actors:** System; authorized reviewers.
- **Steps:** 1) Operation completes. 2) Audit record created: who/what/when/changes/reference/prior-current state. 3) Reviewer searches/filters when needed.
- **Decisions:** Which operations are audited (as per §19.2). **Inputs:** Operation details. **Outputs:** Audit record.
- **Exceptions:** Audit recording fails → operation must not silently proceed unaudited (TBC policy).
- **Rules:** BRU-11. **End state:** Permanent, reviewable record.

### Background Business Operations (supporting WF-09, WF-11)

| Operation | Business Reason | Trigger | Expected Result | User Waits? | Notify on Completion? |
| --- | --- | --- | --- | --- | --- |
| AI financial analysis | May take time | User request | Analysis | No (user may continue) | Yes |
| AI report summarization | Same | User request | Summary | Optionally short wait | Yes if delayed |
| Cash-flow forecasting | Data-heavy | User request / schedule | Forecast | No | Yes |
| Large financial report generation | Volume | User request | Report | No | Yes |
| Notification processing | Must not delay operations | Event | Delivered notifications | No | n/a |
| Anomaly detection | Scans history | New expense / schedule | Flagged items | No | Yes, when anomalies found |
| Scheduled financial analysis | Regular insight | Schedule (TBD) | Periodic insights | No | Yes |

---

## 22. Acceptance Criteria

| ID | Criterion |
| --- | --- |
| AC-01 | A valid invoice calculates the correct total (Subtotal + Tax − Discount). |
| AC-02 | Payments correctly reduce the outstanding invoice balance; multiple payments accumulate correctly. |
| AC-03 | Invoice status reflects payment status (Partially Paid, Paid, Overdue). |
| AC-04 | Unbalanced journal entries cannot be posted; posted entries remain balanced. |
| AC-05 | The trial balance shows total debits equal total credits. |
| AC-06 | Financial reports are derived from posted accounting data and agree with the ledger. |
| AC-07 | Any reported financial figure can be traced back to its source transaction. |
| AC-08 | Unauthorized users cannot access restricted financial, client, or contract information. |
| AC-09 | AI analysis uses only data the requesting user is authorized to see. |
| AC-10 | AI output contains no financial values absent from trusted data; facts and generated commentary are distinguishable. |
| AC-11 | Important financial operations (invoices, payments, expenses, journal entries), permission changes, and contract changes are auditable with who/what/when/change. |
| AC-12 | Relevant users receive notifications for the defined events (task assignment, deadline, payment, overdue invoice, contract change) promptly after they occur. |
| AC-13 | A lead can be taken through the full lifecycle (opportunity → client → contract → assignment → task → invoice → payment → accounting → report) with visible linkage at each step. |
| AC-14 | A completed task updates assignment progress and manager visibility. |
| AC-15 | A background operation (e.g., AI analysis) lets the user continue working and notifies them on completion. |
| AC-16 | Posted journal entries cannot be edited/deleted; corrections appear as separate traceable entries (if BRP-01 confirmed). |
| AC-17 | Management dashboard figures match the financial reports. |
| AC-18 | A failed notification does not cause the underlying business operation to fail or become inconsistent. |

---

## 23. Assumptions

| ID | Assumption |
| --- | --- |
| A-01 | The company is a single legal entity with a single operating currency (currency TBD). |
| A-02 | Users are internal staff; clients do not log in (customer portal TBD). |
| A-03 | All users have network access during working hours. |
| A-04 | Service pricing/billing basis is defined per contracted service (details TBD). |
| A-05 | Tax calculation is provided as a rate/amount entered or configured; legal tax compliance rules are not automated in this release (TBD). |
| A-06 | An external AI provider is available (provider TBD). |
| A-07 | Initial chart of accounts will be defined by the Finance stakeholder (TBD). |
| A-08 | Accounting policy for when revenue is recognized (on invoice vs on payment) is TBD. |
| A-09 | Data is created within FINORA; bulk migration from legacy systems is out of scope unless later decided (TBD). |
| A-10 | Development is by a small student team within a fixed academic timeline. |

---

## 24. Dependencies

| ID | Dependency | Impact |
| --- | --- | --- |
| D-01 | Accurate, complete accounting data | Reports, dashboards, AI rely on it |
| D-02 | User, role, and permission data | Access, notifications, AI scoping |
| D-03 | CRM data (leads → clients → contracts) | Starts the whole lifecycle |
| D-04 | Financial transactions (invoices, payments, expenses) | Drive accounting |
| D-05 | Employee and organizational data | Assignment, tasks, workload |
| D-06 | External AI service | AI capabilities; availability and terms TBD |
| D-07 | Notification delivery capability | Real-time awareness |
| D-08 | Well-defined workflows and policies (approvals, corrections) | Must be decided before SRS finalization |
| D-09 | Background processing capability | Long-running operations |
| D-10 | Stakeholder availability for confirmation of TBD items | Requirements completeness |

---

## 25. Constraints

| ID | Constraint |
| --- | --- |
| C-01 | **Financial data integrity:** debits equal credits; invoice/payment arithmetic exact. |
| C-02 | **Security and authorization:** role/permission-based access for all data, including AI and notifications. |
| C-03 | **Data privacy:** client and financial data must be protected; data shared with the AI provider must be limited. |
| C-04 | **AI reliability:** AI is advisory; cannot be a source of financial truth. |
| C-05 | **Traceability:** the business chain must remain linkable end to end. |
| C-06 | **Project scope:** no unrelated modules; scope is limited to listed areas. |
| C-07 | **Development timeline:** graduation project timeline limits breadth; Must Have items prioritized first. |
| C-08 | **Team size/skills:** small team using the stated technology direction. |
| C-09 | Unconfirmed policies (corrections, approvals) cannot be treated as final. |

---

## 26. Risks

| ID | Risk | Impact | Likelihood | Mitigation |
| --- | --- | --- | --- | --- |
| R-01 | Incorrect financial calculations | High | Medium | Business rules BRU-01–03; acceptance tests with known examples; reconciliation checks (trial balance) |
| R-02 | Unauthorized access to financial/client data | High | Medium | Role/permission model; scope enforcement everywhere (incl. AI, notifications); audit of permission changes |
| R-03 | Incorrect AI analysis | Medium–High | Medium | AI uses trusted numbers only; facts vs commentary separation; human review; stated limitations |
| R-04 | AI hallucination of financial values | High | Medium | Principle: no invented numbers; figures supplied by trusted calculations; validation of numeric output |
| R-05 | Data inconsistency across modules | High | Medium | Single accounting truth; workflow-driven postings; consistency checks |
| R-06 | Missing audit information | High | Medium | Defined auditable operations; audit review acceptance criteria |
| R-07 | Broken workflow integration (modules behave as silos) | High | Medium | End-to-end lifecycle acceptance test; traceability matrix |
| R-08 | Notification failures or notification overload | Medium | Medium | Notifications retained in history; priorities; preferences (TBD); failure isolation |
| R-09 | Incorrect reporting | High | Low–Medium | Reports only from posted accounting data; dashboard/report agreement check |
| R-10 | Undecided policies delay design (approvals, corrections, timesheets) | Medium | High | Resolve Open Questions early; mark TBD in SRS |
| R-11 | Scope creep (chat, portal, extras) | Medium | Medium | Strict scope sections; MoSCoW |
| R-12 | AI provider unavailable/changes terms | Medium | Medium | AI is non-critical to core ERP; graceful degradation |
| R-13 | Timeline overrun | Medium–High | Medium–High | Prioritize Must Have; staged delivery |
| R-14 | Sensitive data exposed to external AI provider | High | Low–Medium | Minimum data, authorized scope, provider policy decision (TBD) |

---

## 27. Technology / Architectural Considerations

*Short section only. These are implementation decisions to be detailed in the SRS and Architecture documents.*

| Technology / Approach | Business Capability Supported | Why It Matters |
| --- | --- | --- |
| ASP.NET Core Web API | Delivers FINORA's business operations and information to users | Enables a unified platform |
| SQL Server + Entity Framework Core | Reliable, consistent storage of business and financial data | Supports data integrity and consistency |
| Clean Architecture | Separation of business rules from technology | Maintainability and testability of rules like balanced entries |
| ASP.NET Identity + JWT Authentication | Verified user identity and secure sessions | Supports confidentiality |
| Role/Permission Authorization | Role-appropriate access to data and operations | Supports data scope, AI scope, notifications |
| MediatR / CQRS-style separation | Clear separation and organization of business commands (state-changing) and queries (information retrieval); reaction to business events | Supports Sections 18 and §28-type workflows, consistency, maintainability |
| SignalR | Real-time notifications and live updates | Supports timely awareness (Section 17) |
| Background processing | Long-running operations without blocking users | Supports Section 21 background operations |
| AI services | Financial intelligence capabilities | Supports Section 16 within the stated principles |

### Command / Query Business Distinction

| Commands (change business state) | Queries (retrieve information) |
| --- | --- |
| Create Client | Get Client Details |
| Create Contract | Get Employee Tasks |
| Assign Task | Get Invoice Status |
| Create Invoice | Get Account Balance |
| Record Payment | Get Revenue |
| Record Expense | Get Profit |
| Post Journal Entry | Get Financial KPIs |

**Business need:** commands must be validated, authorized, audited, and may trigger events and notifications; queries must be fast, authorized, and never alter data. Keeping the two distinct supports predictable behavior, auditing, and maintainability.

---

## 28. Traceability Matrix

### 28.1 Core Lifecycle

| Business Goal | Business Requirement | Business Process | Business Capability | Expected Business Outcome |
| --- | --- | --- | --- | --- |
| BO-02 Connect CRM with finance | BR-FR-007–016 | WF-01, WF-02 | CRM, Contracts | Won business becomes contractual work |
| BO-03 Task/assignment management | BR-FR-018–025 | WF-03, WF-04 | Assignments, Tasks | Clear delivery ownership and progress |
| BO-04 Productivity visibility | BR-FR-023, 028, 059, 061 | WF-04, WF-05 | Workload, timesheets, KPIs | Informed management of work |
| BO-05 Invoice and payment tracking | BR-FR-030–037 | WF-06, WF-07 | Invoicing, Payments | Accurate receivables |
| BO-06 Financial integrity | BR-FR-031, 035, 042–050 | WF-08 | Accounting core | Balanced, trusted books |
| BO-07 Financial reporting | BR-FR-051–057 | WF-09 | Reports | Reliable reports |
| BO-08 Management visibility | BR-FR-058–060, 075 | WF-10 | Dashboards/KPIs | Faster decisions |
| BO-11 / BO-12 AI insights | BR-FR-062–067, 074 | WF-11 | AI Intelligence | Faster understanding, early warnings |

**Full chain:** CRM → Contract → Assignment → Task → Invoice → Payment → Accounting → Reporting → AI is covered by BR-FR-007 through BR-FR-067 and AC-13.

### 28.2 Business Event → Real-Time Notification

| Business Goal | Requirement | Process | Capability | Outcome |
| --- | --- | --- | --- | --- |
| BO-09 Timely notifications | BR-FR-068–070 | WF-12; EV-01–16 | Real-time notifications | Right person informed at the right time (AC-12, AC-18) |

### 28.3 Financial Operation → Audit Trail

| Business Goal | Requirement | Process | Capability | Outcome |
| --- | --- | --- | --- | --- |
| BO-10 Auditability | BR-FR-006, 046, 050, 072, 073 | WF-13 | Audit trail | Accountability and investigation (AC-11, AC-16) |

### 28.4 Rules to Acceptance

| Rule | Requirement | Acceptance |
| --- | --- | --- |
| BRU-01 | BR-FR-044 | AC-04, AC-05 |
| BRU-02 | BR-FR-031 | AC-01 |
| BRU-03 | BR-FR-035 | AC-02 |
| BRU-04/05/06 | BR-FR-050, 051–057 | AC-06, AC-07, AC-17 |
| BRU-07 | BR-FR-005 | AC-08 |
| BRU-08/09/10 | BR-FR-066, 067 | AC-09, AC-10 |
| BRU-11 | BR-FR-072 | AC-11 |

---

## 29. Out of Scope

- Payroll, salary calculation, HR leave/attendance management.
- Inventory, procurement, fixed assets, manufacturing.
- Online payment gateway integration and bank integration (unless later decided).
- Automated tax filing/government tax system integration.
- Customer-facing portal (TBD; not in the current release).
- Internal chat, video calls, and meetings.
- Multi-company / multi-currency consolidation.
- Mobile-native applications.
- Migration of legacy data (unless later decided).
- AI making financial decisions or autonomously posting transactions.

---

## 30. Future Scope

- Client portal (invoice viewing, document exchange).
- Internal chat/collaboration if justified.
- Multi-currency and multi-company support.
- Bank statement import and reconciliation.
- Approval workflow engine with configurable rules.
- Budgeting and variance analysis.
- Advanced AI (conversational assistant over authorized data, predictive risk scoring, automated document extraction).
- Integration with email/calendar and external accounting/tax systems.
- Advanced audit analytics.

---

## 31. Glossary

| Term | Definition |
| --- | --- |
| **Lead** | A potential customer not yet qualified for a sales pursuit. |
| **Opportunity** | A qualified potential engagement with estimated value, tracked through sales stages. |
| **Client** | An organization or person with whom the company has, or is establishing, a business relationship. |
| **Contract** | A formal agreement defining services, terms, period, and value between the company and a client. |
| **Service** | A professional offering (Accounting, Consulting, Tax, Audit) included in a contract. |
| **Assignment** | The handing of a contracted service to a responsible manager for delivery. |
| **Task** | A specific unit of work assigned to an employee within an assignment. |
| **Timesheet** | A record of time an employee spends on work. |
| **Invoice** | A bill issued to a client for services, with subtotal, tax, discount, and total. |
| **Payment** | Money received from a client against an invoice. |
| **Expense** | A cost incurred by the company. |
| **Journal Entry** | A record of a financial transaction with balanced debit and credit lines. |
| **General Ledger** | The complete record of all posted financial movements, by account. |
| **Trial Balance** | A listing of account balances confirming total debits equal total credits. |
| **Chart of Accounts** | The structured list of accounts used to classify financial transactions. |
| **KPI** | A key performance indicator measuring business performance. |
| **Financial Analysis** | Interpretation of financial data to explain performance and risks. |
| **Anomaly Detection** | Identification of unusual patterns (e.g., suspicious expenses) for review. |
| **Audit Trail** | A chronological record of who did what, when, and what changed. |
| **Business Event** | A meaningful occurrence in the business (e.g., payment received) that may trigger reactions and notifications. |
| **Command / Query** | A state-changing operation / an information-retrieval operation. |
| **Accounts Receivable** | Amounts owed to the company by clients. |
| **Accounts Payable** | Amounts the company owes to others. |
| **Remaining Balance** | Invoice total minus total payments received. |

---

## 32. Open Questions / TBD Decisions

| ID | Question | Related | Owner |
| --- | --- | --- | --- |
| OQ-01 | Are customer-facing accounts (client portal) required? | Stakeholders, Scope | Product owner |
| OQ-02 | What are the exact approval workflows (contracts, expenses, timesheets, invoices)? | WF-02, WF-05, WF-06 | Management |
| OQ-03 | Are timesheets mandatory for all services, or only time-based ones? | L, WF-05 | Management/Finance |
| OQ-04 | What are the exact notification preferences, recipients, and channels beyond real time? | §17 | Product owner |
| OQ-05 | Is internal chat required? | §17.4 | Product owner |
| OQ-06 | Which financial reports are mandatory for the first release? | §20 | Finance/Management |
| OQ-07 | Which AI model/provider will be used, and what data may be shared with it? | §16 | Team / supervisor |
| OQ-08 | What approach to anomaly detection (rules, statistics, AI)? | BR-FR-063 | Team |
| OQ-09 | What is the forecasting period (e.g., 30/60/90 days)? | BR-FR-064 | Finance |
| OQ-10 | What is the accounting correction/reversal policy? (BRP-01 confirmation) | BR-FR-046 | Finance |
| OQ-11 | When is revenue recognized (invoice vs payment)? Which events create journal entries automatically? | WF-08 | Finance |
| OQ-12 | What is the billing basis per service (fixed, hourly, milestone)? | H, WF-06 | Management |
| OQ-13 | Who creates assignments (Sales, Management, Manager)? | WF-03 | Management |
| OQ-14 | Can one user hold multiple roles? What may Admin see of business data? | §8 | Product owner |
| OQ-15 | Is Accounts Payable in scope for the first release, and how are supplier bills handled? | BR-FR-055 | Finance |
| OQ-16 | Operating currency, tax handling, and rounding policy? | A-01, A-05 | Finance |
| OQ-17 | Audit retention period and who may review audit records? | §19 | Management/Admin |
| OQ-18 | Which task statuses and contract/invoice states are final? | §12 | Product owner |
| OQ-19 | Are accounting periods closed/locked? | BRP-11 | Finance |
| OQ-20 | Are availability and performance targets defined? | §15 | Team / supervisor |

---

### Final Quality Check (summary)

All 21 business areas are covered; roles are consistent across Sections 7, 8, and 13; the lifecycle is consistent in Sections 2, 11, 21, and 28; accounting is the trusted source and AI is advisory only; real-time notifications have triggers, recipients, and reasons; business events have outcomes; audit covers financial operations; commands and queries are separated at the business level; SignalR and MediatR appear only as implementation technologies in Section 27; unknowns are marked TBD; requirements are testable via Section 22; the system is presented as one integrated ERP.