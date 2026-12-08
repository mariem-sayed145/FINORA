# DOCUMENT 3 — FINORA API Specification

## Document Metadata

| Item | Value | 
| --- | --- |
| Document | Document 3 — FINORA API Specification |
| Version | 1.0 (Draft) |
| Date | 7 October 2026 |
| Source of truth | Document 1 — FINORA SRS v1.0 (Draft), which derives from FINORA BRD v1.0 |
| Companion documents | Document 2 — FINORA Database Requirements Specification |
| Output file | `FINORA-API-Specification.md` |
| Scope | Target HTTP/JSON REST API and SignalR contract. §36 is a non-normative implementation-status snapshot; it does not change business requirements. |

**Status legend (used throughout)**

| Marker | Meaning |
| --- | --- |
| **Confirmed** | Directly required by the SRS. |
| **Recommendation** | Technical API-design decision made here where the SRS leaves endpoint details open. Not an approved business requirement. |
| **TBD — Requires Architectural/Product Decision** | Unresolved in the SRS and carried over unchanged. It is not silently converted into confirmed functionality. |
| **TBD — Requires Performance/API Decision** | A measurable value (page size, limits) that is not defined. |
| **(BRD)** after a role | The BRD or SRS explicitly gives this role the capability. |
| **(TBD)** after a role | The role's access is not defined. The role is listed only as a candidate. |

---

## 1. API Overview

**Purpose.** This document defines the complete HTTP API surface of FINORA for backend implementation, frontend integration, Postman and OpenAPI generation, testing, and sprint planning. It covers the lifecycle Lead → Opportunity → Client → Contract → Service → Assignment → Task → Document/Timesheet → Invoice → Payment → Journal Entry → Ledger → Reports → Dashboard → AI Analysis, together with identity, notifications, audit, and background jobs.

**Summary of the API surface**

| # | Module | Section | HTTP endpoints |
| -: | --- | --- | -: |
| 1 | Authentication | 11 | 5 |
| 2 | Users, Roles & Permissions | 12 | 16 |
| 3 | Organization & Employees | 13 | 14 |
| 4 | CRM (Leads, Opportunities, Clients, Activities) | 14 | 28 |
| 5 | Contracts & Services | 15 | 22 |
| 6 | Assignments & Tasks | 16 | 18 |
| 7 | Documents | 17 | 8 |
| 8 | Timesheets | 18 | 7 |
| 9 | Invoices | 19 | 14 |
| 10 | Payments | 20 | 5 |
| 11 | Expenses | 21 | 11 |
| 12 | Accounting | 22 | 24 |
| 13 | Reports | 23 | 10 |
| 14 | Dashboards | 24 | 4 |
| 15 | Notifications | 25 | 5 |
| 16 | Audit | 27 | 2 |
| 17 | Background Jobs | 28 | 4 |
| 18 | AI | 29 | 7 |
| 19 | Health & System (technical) | 30 | 4 |
| | **Total HTTP endpoints** | | **208** |
| | SignalR hubs (not REST) | 26 | 1 |

**Capabilities that need no HTTP endpoint (N/A — Internal/Infrastructure)**

| Capability | SRS | Reason |
| --- | --- | --- |
| Business event publication and handling | SRS-FR-080, §20 | Internal MediatR/application events raised after commit. |
| Audit recording | SRS-FR-081, SRS-AUD-001/004 | Written internally in the same transaction. Only review is exposed. |
| Overdue detection | SRS-FR-044 | Scheduled internal job. Its effects are visible through invoices and notifications. |
| Notification delivery processing | SRS-FR-077 | Internal pipeline. Clients use the SignalR hub plus the notification REST queries. |
| Internal chat | SRS-FR-085 | Won't Have in this release. |

---

## 2. API Design Principles

1. **RESTful HTTP/JSON, resource-oriented** (SRS-API-001). Plain CRUD uses nouns and HTTP verbs.
2. **Explicit action endpoints for business operations** (SRS-API-001). Examples are issue invoice, post journal entry, convert opportunity, record payment, reverse payment, change status, assign task, and request AI analysis. They are `POST /{resource}/{id}/{action}`. They are never disguised `PUT` updates.
3. **DTO-based contracts** (SRS-API-002). Domain entities are never exposed.
4. **Backend-controlled values are read-only for clients.** Examples are invoice `subtotal`, `total`, `totalPaid`, `remainingBalance`, derived `status`, entry numbers, `progress`, and balances (SRS-INT-002, SRS-INV-003, SRS-INV-008). A request that contains such a field is rejected with `400` (Recommendation).
5. **Accounting is the single trusted source of financial truth** (SRS-ACC-001). Reports, dashboards, and AI figures are read from posted accounting data or reconciled data.
6. **AI is strictly read-only and advisory** (SRS-AI-009). No AI endpoint changes business or financial state.
7. **Authorization on every operation** (SRS-FR-007, SRS-AUTHZ-007). This covers the permission and the data scope.
8. **Consistency.** There is one success envelope, one error envelope, one pagination convention, and one set of filter/sort conventions.
9. **Technical choices not made in the SRS are labelled Recommendation or TBD.** Permission names are all Recommendations because the permission catalog is TBD (SRS-TBD-03).

**Authorization notation per endpoint**

| Field | Meaning |
| --- | --- |
| Roles | Roles that may call the endpoint. `(BRD)` means defined by BRD/SRS. `(TBD)` means a candidate only (permission matrix undecided, SRS §5). |
| Permission | A Recommendation, formatted `Resource.Action`. |
| Scope | Company-wide, ownership-scoped (TBD), department-scoped (TBD), manager/team-scoped, self, or TBD. Out-of-scope resources may return `404` instead of `403` (SRS-AUTHZ-008, Recommendation). |

**Role abbreviations:** Admin = ADM, CEO/Management = MGT, Finance = FIN, HR, Sales = SAL, Manager = MGR, Employee = EMP.

---

## 3. Base URL & Versioning

| Item | Value |
| --- | --- |
| Base path | `/api/v1` |
| Real-time hub | `/hubs/notifications` (not under `/api/v1`, see §26) |
| Technical endpoints | `/health`, `/health/live`, `/health/ready` (see §30) |
| Host / domain | TBD (deployment decision) |
| Transport | HTTPS only (SRS-NFR-001) |

**Versioning (SRS-API-008).** The URL segment `/api/v1/` is used from the start. The SRS leaves the exact mechanism TBD. This document therefore uses URL versioning throughout. It is **Recommendation**, with the long-term strategy (deprecation policy, header-based alternative) **TBD — Requires Architectural/Product Decision**.

---

## 4. Authentication & Authorization

- **Authentication:** `Authorization: Bearer <accessToken>` on every endpoint except `POST /auth/login` and `POST /auth/refresh`. Technical health endpoints are described in §30 (SRS-API-006).
- **Tokens:** a short-lived JWT access token and a rotating single-use refresh token (SRS-AUTH-002/004). Lifetimes are **TBD** (SRS-TBD-01).
- **Claims:** the access token carries identity and role claims. Fine-grained permissions are evaluated server-side from the authoritative store, so permission changes take effect without waiting for token expiry (SRS-AUTH-010, Recommendation).
- **Order of checks:** authenticate → authorize permission → apply data scope → validate → execute (SRS-CQRS-003).
- **Authorization failures:** `401` means unauthenticated and `403` means authenticated but forbidden. Out-of-scope resources may return `404` (SRS-AUTHZ-008).
- **Sensitive operations** that are always audited and need explicit permissions (SRS-AUTHZ-009): post journal entry, record payment, cancel invoice, change permissions, change contract status, request AI analysis.
- **Permission matrix:** the role/operation matrix is **TBD** (SRS §5). Role lists in this document follow the BRD-defined cells and mark the rest `(TBD)`.

---

## 5. Standard Request Conventions

| Topic | Convention |
| --- | --- |
| Content type | `application/json; charset=utf-8`. File upload uses `multipart/form-data` (§17). |
| Property naming | `camelCase` (Recommendation). |
| Identifiers | `Guid` strings. |
| Dates / times | ISO 8601, timestamps in UTC (SRS-API-011, SRS-NFR-015). Date-only fields use `yyyy-MM-dd`. |
| Money | Exact decimal (SRS-INV-004, SRS-INT-008). The JSON wire form (number or string) is **TBD**. Examples show numbers. A single currency is assumed and the currency code is **TBD** (SRS-INV-013). |
| Enums | Stable `PascalCase` strings. Allowed values are listed per endpoint. |
| Unknown / backend-controlled fields | Rejected with `400` (Recommendation). |
| Correlation id | Optional request header `X-Correlation-Id`. If absent, the server generates one. It is always returned in the `X-Correlation-Id` response header and in the body (SRS-NFR-011). |
| Idempotency | `Idempotency-Key: <unique-key>` request header (§9). |
| Concurrency token | See §10. Where an endpoint says **Concurrency: Required**, the client sends the token from its last read. The wire representation is **TBD**. Examples show a body field `version` for illustration only. |
| Partial updates | Not supported. `PUT` replaces all client-editable fields of the resource. State changes use action endpoints. |
| Deletion | Business records with history are never deleted. They are deactivated or cancelled (BRP-05). `DELETE` appears only where the SRS permits it (draft journal entries and lines, documents (soft), invoice lines on drafts, contracted services on drafts, role assignment, client without history). |

---

## 6. Standard Response Conventions

There is **one** success envelope and **one** error envelope (SRS-ERR-001).

**Single resource / action result**

```json
{
  "data": {},
  "message": null,
  "correlationId": "7f0c5b1e-2f3a-4c0e-9a55-3c7e4d1c9b10"
}
```

**Collection**

```json
{
  "data": [],
  "pagination": {
    "page": 1,
    "pageSize": 20,
    "totalCount": 100,
    "totalPages": 5
  },
  "correlationId": "7f0c5b1e-2f3a-4c0e-9a55-3c7e4d1c9b10"
}
```

**Error**

```json
{
  "error": {
    "code": "SRS-ERR-422",
    "message": "Payment exceeds the remaining invoice balance.",
    "details": [
      { "field": "amount", "code": "PAYMENT_EXCEEDS_BALANCE", "message": "Maximum allowed is 2500.00." }
    ],
    "correlationId": "7f0c5b1e-2f3a-4c0e-9a55-3c7e4d1c9b10"
  }
}
```

- `details[].code` is a stable machine-readable reason (Recommendation). `error.code` is always one of the SRS codes.
- `204 No Content` responses have no body.
- In every endpoint card below, **Resp** names the DTO placed inside `data`.
- Non-JSON responses (file download) are described on their own endpoints.

---

## 7. Error Handling

| HTTP | SRS code | Use |
| --- | --- | --- |
| 400 | SRS-ERR-400 | Malformed or missing fields, unknown/backend-controlled fields, invalid query parameters. All failing fields are listed together (SRS-ERR-002). |
| 401 | SRS-ERR-401 | Missing, invalid, or expired token. Also the generic login failure (SRS-AUTH-008). |
| 403 | SRS-ERR-403 | Authenticated but lacking permission or scope. |
| 404 | SRS-ERR-404 | Resource not found or hidden by scope. |
| 409 | SRS-ERR-409 | Duplicate, stale concurrency token, idempotency-key conflict, protected record (client deletion, edit of posted entry). |
| 422 | SRS-ERR-422 | Business-rule violation: invalid workflow transition, payment exceeds balance, accounting imbalance, invalid financial transaction. |
| 500 | SRS-ERR-500 | Unexpected error. No stack trace or sensitive data. |
| 502 | SRS-ERR-502 | Upstream service returned an invalid response (for example AI provider). |
| 503 | SRS-ERR-503 | Upstream or required service unavailable (for example AI provider). Carries `details[].code = AI_PROVIDER_UNAVAILABLE` for AI. |

- **Cards:** "Errors" lists only the codes specific to the endpoint. `401` and `500` apply to every authenticated endpoint and are not repeated.
- **Rate limiting:** `429` is not part of the SRS error model. Rate limiting is required (SRS-NFR-002, SRS-API-014) but its thresholds and response shape are **TBD**. A `429` with `Retry-After` is a Recommendation (see §31).

---

## 8. Pagination, Filtering, Sorting & Search

**Pagination (SRS-API-004)**

| Parameter | Type | Default | Description |
| --- | --- | --- | --- |
| `page` | int ≥ 1 | 1 | Page number. |
| `pageSize` | int ≥ 1 | 20 | Items per page. |

Default and maximum sizes are **TBD — Requires Performance/API Decision**. **Recommendation:** default 20, maximum 100. Responses always include `pagination.totalCount` and `pagination.totalPages`.

**Std list parameters.** Every collection endpoint accepts them, and the cards write them as **Std**.

| Parameter | Type | Description |
| --- | --- | --- |
| `page`, `pageSize` | int | Pagination. |
| `sortBy` | string | Whitelisted field only. Unknown field → `400`. The allowed fields are listed per endpoint. |
| `sortDirection` | `asc` or `desc` | Default `asc`, or newest first where noted. |
| `search` | string | Text match over the whitelisted fields named per endpoint. Full-text search needs are **TBD** (SRS-API-005). |

- **Filters** are endpoint-specific, whitelisted, and have business meaning. Date ranges use `from` and `to` (inclusive, ISO date or timestamp).
- **Enum filters** accept one value (comma-separated lists are a Recommendation).
- **Nested sub-collections** with bounded size (invoice lines, journal lines, contract services) are returned unpaginated.

---

## 9. Idempotency

SRS-API-009 and SRS-PAY-006 require financial commands to accept an idempotency key.

**Header:** `Idempotency-Key: <unique-key>`. This is the canonical location (Recommendation). A body field named `idempotencyKey` is not used. Keys are opaque strings of 8–128 characters, unique per user and endpoint.

| Behaviour | Rule |
| --- | --- |
| First request | Processed normally. The outcome (status and body) is stored against the key. |
| Same key, same payload | The original outcome is returned. The response carries the header `Idempotent-Replayed: true` (Recommendation). No second financial effect occurs. |
| Same key, different payload | `409` (`details[].code = IDEMPOTENCY_KEY_REUSED`). |
| Same key while the first request is still running | `409` with `Retry-After` (Recommendation). |
| Missing key where Required | `400`. |
| Key retention window | **TBD — Requires Architectural/Product Decision**. |

**Evaluation of financial commands**

| Command | Endpoint | Idempotency | Basis |
| --- | --- | --- | --- |
| Create Invoice | `POST /invoices` | **Required** | SRS-API-009 |
| Record Payment | `POST /invoices/{id}/payments` | **Required** | SRS-API-009, SRS-PAY-006 |
| Post Journal Entry | `POST /journal-entries/{id}/post` | **Required** | SRS-API-009 |
| Reverse Payment | `POST /payments/{id}/reverse` | **Required** | SRS-API-009 |
| Reverse Journal Entry | `POST /journal-entries/{id}/reverse` | **Required** (Recommendation) | "Reversal" in SRS-API-009 |
| Issue / Cancel / Credit Invoice | `POST /invoices/{id}/issue` etc. | **Required** (Recommendation) | Other financial corrections. Duplicate posting effects must be prevented. |
| Record Expense | `POST /expenses` | Optional (Recommendation: supported) | The SRS lists no expense key, but expense recognition may create a journal entry. |
| Create Journal Entry (draft) | `POST /journal-entries` | Optional | No financial effect until posted. |
| AI job submissions | `POST /ai/*` | Optional | Avoids duplicate jobs. No financial effect. |

---

## 10. Concurrency

SRS-API-010, SRS-PAY-009, SRS-INT-006, and SRS-TBD-11 require protection against lost updates on invoices, payments, contracts, tasks, and other mutable financial/business records. Stale updates return `409` (SRS-ERR-409).

**Mechanism: TBD — Requires Architectural/Product Decision.** The candidate approaches are:

| Approach | Description |
| --- | --- |
| ETag / If-Match | The server returns `ETag` on reads. The client sends `If-Match` on writes. |
| RowVersion / Version field | The DTO carries an opaque `version` value. The client echoes it in the write request body. |

This document does not choose between them. It states only **where** concurrency is required. Every DTO of a mutable concurrency-controlled resource carries an opaque `version` value, which is the token whichever transport is chosen.

| Resource | Concurrency |
| --- | --- |
| Invoice (update, lines, issue, cancel, credit) | **Required** |
| Payment (reverse) | **Required** |
| Contract (update, status actions) | **Required** |
| Task (update, assign, status) | **Required** |
| Journal entry (update, lines, post, reverse) | **Required** (Recommendation) |
| Chart-of-accounts account (update, deactivate) | **Required** (Recommendation, SRS-INT-006) |
| Expense (update, approve/reject) | **Required** (Recommendation) |
| Assignment (assign-manager, status actions) | Required (Recommendation) |
| Other mutable resources (leads, clients, employees, etc.) | Optional (Recommendation: supported) |

Server-side atomic concurrency for payments against one invoice holds regardless of client behaviour (SRS-PAY-009). A concurrent conflict returns `409` with `details[].code = CONCURRENCY_CONFLICT`, and the client re-reads and retries.

---

## 11. Authentication APIs

Defined by SRS-FR-002, SRS-FR-003, SRS-AUTH-001..011, SRS-API-006.

**E001 · `POST /api/v1/auth/login`** — Sign in
- Auth: Public · Permission: — · Scope: n/a
- SRS: SRS-FR-002, SRS-AUTH-001, 002, 007, 008, 009
- Request: `{"identifier":"jane.doe@company.example","password":"********"}`
- Validation: identifier and password required. The account must be Active. Inactive or Locked accounts cannot sign in. The failure message is generic and never reveals whether the identifier exists. Failed attempts are counted and the lockout threshold is **TBD**.
- Resp: `200` `LoginResultDto`
```json
{
  "data": {
    "tokenType": "Bearer",
    "accessToken": "<jwt>",
    "accessTokenExpiresAt": "2026-10-07T10:15:00Z",
    "refreshToken": "<opaque>",
    "refreshTokenExpiresAt": "2026-10-14T10:00:00Z",
    "user": { "id": "guid", "employeeId": "guid", "displayName": "Jane Doe", "roles": ["Finance"] }
  },
  "message": null,
  "correlationId": "guid"
}
```
- Errors: 400 (missing fields), 401 (invalid credentials, inactive, or locked; one identical message for all)
- Idempotency: N/A · Concurrency: N/A
- Audit: login success/failure/lockout recorded (SRS-AUTH-009). Token lifetimes are TBD.

**E002 · `POST /api/v1/auth/refresh`** — Rotate tokens
- Auth: Public (valid refresh token) · Permission: — · Scope: n/a
- SRS: SRS-AUTH-002, 004, 005, API-006
- Request: `{"refreshToken":"<opaque>"}`
- Validation: the token must be valid, unexpired, and unused. Rotation is single-use. Reuse of a revoked token invalidates the whole token family (Recommendation, SRS-AUTH-004). The user must still be Active.
- Resp: `200` `LoginResultDto` (a new access and refresh token)
- Errors: 400, 401 (invalid, expired, or revoked token; family revoked on reuse)
- Idempotency: N/A (single-use by design) · Concurrency: N/A

**E003 · `POST /api/v1/auth/logout`** — Sign out
- Auth: Authenticated · Permission: — · Scope: self
- SRS: SRS-FR-003, SRS-AUTH-005
- Request: `{"refreshToken":"<opaque>"}`
- Validation: the token belongs to the caller. Logging out an already-revoked token is a no-op `204`.
- Resp: `204`
- Errors: 400
- Idempotency: Not applicable (naturally idempotent) · Concurrency: N/A
- Note: the access token stays valid until expiry unless a revocation check is adopted (**TBD**, SRS-AUTH-005).

**E004 · `GET /api/v1/auth/me`** — Current user profile and effective permissions (**Recommendation**)
- Auth: Authenticated · Permission: — · Scope: self
- SRS: SRS-AUTH-010, SRS-FR-007, SRS-AUTHZ-001/002
- Request: none
- Resp: `200` `CurrentUserDto` `{id, employeeId, displayName, roles[], permissions[]}`. `permissions[]` is informational. The server stays authoritative.
- Errors: —
- Idempotency: N/A · Concurrency: N/A

**E005 · `POST /api/v1/auth/change-password`** — Change own password (**Recommendation**; policy TBD)
- Auth: Authenticated · Permission: — · Scope: self
- SRS: SRS-AUTH-006, SRS-AUTH-009
- Request: `{"currentPassword":"...","newPassword":"..."}`
- Validation: the current password is correct. The new password satisfies the password policy (**TBD**, SRS-TBD-02).
- Resp: `204`. All refresh tokens of the user are revoked (SRS-AUTH-005).
- Errors: 400, 401, 422 (policy violation)
- Idempotency: N/A · Concurrency: N/A

> **TBD — Requires Architectural/Product Decision:** "Forgot password" and "reset password" endpoints are not defined. Reset needs an email/SMS channel that the SRS does not define (SRS-AUTH-006). Forced password change on first login is also TBD. No endpoint is defined for these.

---

## 12. User & Authorization APIs

Roles are managed only by Admin (BRD). One user maps to at most one employee (SRS-ORG-001). Multi-role per user is **TBD** (OQ-14). The endpoints below allow a collection of roles and the server enforces a single role until the decision is made.

### 12.1 Users

**E006 · `POST /api/v1/users`** — Create user account
- Roles: ADM (BRD) · Permission: `Users.Create` (Rec.) · Scope: company-wide
- SRS: SRS-FR-001, SRS-AUTH-001, SRS-ORG-001
- Request: `{"employeeId":"guid","identifier":"jane.doe@company.example","initialPassword":"...","roleIds":["guid"]}`
- Validation: the employee exists and is Active. The employee has no account yet. The identifier is unique. The password follows the policy (**TBD**). `roleIds` is optional at creation (Rec.), and each role must exist.
- Resp: `201` `UserDto` `{id, employeeId, identifier, status:"Active", roles[], createdAt}`
- Errors: 400, 403, 404 (employee not found), 409 (duplicate account or identifier), 422
- Idempotency: Optional · Concurrency: N/A
- Audit: yes.

**E007 · `GET /api/v1/users`** — List users
- Roles: ADM (BRD) · Permission: `Users.Read` · Scope: company-wide (account data)
- SRS: SRS-FR-001, 004, 005
- Query: Std + `status` (Active, Inactive, Locked), `roleId`, `employeeId`. `sortBy`: identifier, createdAt, status. `search`: identifier, display name.
- Resp: `200` `PagedList<UserDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E008 · `GET /api/v1/users/{id}`** — Get user
- Roles: ADM · Permission: `Users.Read` · Scope: company-wide
- SRS: SRS-FR-001, 004
- Path: `id` (Guid, required)
- Resp: `200` `UserDto`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E009 · `POST /api/v1/users/{id}/deactivate`** — Deactivate account
- Roles: ADM (BRD) · Permission: `Users.Deactivate` · Scope: company-wide
- SRS: SRS-FR-004, SRS-AUTH-005, 007, 009, SRS-AUTHZ-009
- Request: `{"reason":"Left the company"}` (reason optional, Rec.)
- Validation: the last Admin cannot be deactivated (422). An already-inactive account is a no-op `200`.
- Resp: `200` `UserDto`. All refresh tokens are revoked. The audit record is written.
- Errors: 403, 404, 422 (last Admin)
- Idempotency: N/A (naturally idempotent) · Concurrency: N/A

**E010 · `POST /api/v1/users/{id}/activate`** — Reactivate account (**Recommendation**)
- Roles: ADM · Permission: `Users.Activate` · Scope: company-wide
- SRS: SRS-AUTH-007 (statuses Active/Inactive; the SRS defines no reactivation flow explicitly)
- Request: none
- Validation: the linked employee must be Active (SRS-ORG-004).
- Resp: `200` `UserDto`
- Errors: 403, 404, 422 · Idempotency: N/A · Concurrency: N/A

> **TBD:** an admin "unlock" action for Locked accounts is not defined by the SRS. The implementation also exposes `PUT /api/v1/users/{id}`; see E206 and §36.

**E206 · `PUT /api/v1/users/{id}`** — Update user account (implementation addition)
- Auth: `Identity.Users.Update` · Request: `UpdateUserRequestDto`
- Resp: `200` updated user; `404` when the user does not exist; validation errors return `400`.
- This route is implemented but is not derived from a defined SRS requirement; retain it as an implementation extension unless product scope says otherwise.

**E011 · `GET /api/v1/users/{id}/roles`** — List roles of a user
- Roles: ADM · Permission: `Users.Read` · Scope: company-wide
- SRS: SRS-FR-005, SRS-AUTHZ-001
- Resp: `200` `RoleDto[]`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E012 · `PUT /api/v1/users/{id}/roles`** — Replace assigned roles
- Roles: ADM (BRD) · Permission: `Users.Update` · Scope: company-wide
- SRS: SRS-FR-005, SRS-AUTHZ-009/010, SRS-AUTH-005
- Request: `{"roles":["Finance","Management"]}` (`AssignRolesRequestDto`)
- Validation: the user exists and the requested roles are valid. This replaces the complete role set; multi-role policy remains an open decision (OQ-14).
- Resp: `200` `UserDto`. The role is effective on the next permission evaluation. The change is audited and notifies the user and Admin (N-15). The `PermissionChanged` event is raised, and refresh tokens are revoked per SRS-AUTH-005.
- Errors: 403, 404, 409 (already assigned), 422 (multi-role not allowed)
- Idempotency: N/A (naturally idempotent) · Concurrency: N/A

**E013 · `DELETE /api/v1/users/{id}/roles/{roleId}`** — Remove role
- Roles: ADM · Permission: `Users.AssignRole` · Scope: company-wide
- SRS: SRS-FR-005, SRS-AUTHZ-001/010
- Path: `id` (Guid), `roleId` (Guid)
- Validation: every user keeps at least one role (SRS-AUTHZ-001). The last Admin's Admin role cannot be removed.
- Resp: `204`. Audited, N-15, tokens revoked.
- Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: N/A

### 12.2 Roles & Permissions

The permission catalog and role mapping are **TBD** (SRS-TBD-03). The endpoints expose the catalog once it is defined.

**E014 · `GET /api/v1/roles`** — List roles
- Roles: ADM · Permission: `Roles.Read` · Scope: company-wide
- SRS: SRS-FR-005, 006
- Query: Std. `sortBy`: name.
- Resp: `200` `PagedList<RoleDto>` `{id, name, description, isSystem, userCount}`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E015 · `POST /api/v1/roles`** — Create role (**Recommendation**)
- Roles: ADM · Permission: `Roles.Manage` · Scope: company-wide
- SRS: SRS-FR-006, SRS-AUTHZ-002 (role creation is not stated explicitly; "role exists" is a precondition). The seven BRD roles are expected to be seeded.
- Request: `{"name":"Auditor","description":"..."}`
- Validation: name is unique. Creating roles beyond the seven BRD roles is **TBD** (no new roles may be invented).
- Resp: `201` `RoleDto`
- Errors: 403, 409, 422
- Idempotency: Optional · Concurrency: N/A

**E016 · `GET /api/v1/roles/{id}`** — Get role
- Roles: ADM · Permission: `Roles.Read` · Scope: company-wide
- SRS: SRS-FR-006
- Resp: `200` `RoleDto`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E017 · `PUT /api/v1/roles/{id}`** — Update role (**Recommendation**)
- Roles: ADM · Permission: `Roles.Manage` · Scope: company-wide
- SRS: SRS-FR-006
- Request: `{"name":"...","description":"...","version":"..."}`
- Validation: name is unique. System roles cannot be renamed (Rec.).
- Resp: `200` `RoleDto`
- Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: Optional

**E018 · `GET /api/v1/permissions`** — List permission catalog
- Roles: ADM · Permission: `Permissions.Read` · Scope: company-wide
- SRS: SRS-FR-006, SRS-AUTHZ-002
- Query: Std + `module`. `sortBy`: name, module.
- Resp: `200` `PagedList<PermissionDto>` `{id, name, module, description}`. The catalog contents are **TBD** (SRS-TBD-03).
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E019 · `GET /api/v1/permissions/by-role/{roleId}`** — Permissions of a role
- Roles: ADM · Permission: `Permissions.Read` · Scope: company-wide
- SRS: SRS-FR-006
- Resp: `200` `PermissionDto[]`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E020 · `PUT /api/v1/roles/{id}/permissions`** — Replace permission set of a role
- Roles: ADM (BRD) · Permission: `Permissions.Manage` · Scope: company-wide
- SRS: SRS-FR-006, SRS-AUTHZ-009/010, SRS-AUD-002, EV PermissionChanged
- Request: `{"permissionIds":["guid","guid"],"version":"..."}`
- Validation: every permission exists. A change must not remove the permissions that would leave the system without an Admin able to manage permissions (422).
- Resp: `200` `PermissionDto[]`. The change is audited with old/new values. N-15 is sent to the affected users and Admin.
- Errors: 400, 403, 404, 409, 422
- Idempotency: N/A (naturally idempotent) · Concurrency: Required (Rec.)

---

## 13. Organization & Employee APIs

Aligned with SRS-FR-009/010/011 and SRS-ORG-001..008. The HR role owns the master data. Role assignment is done by Admin, not HR (SRS-ORG-005). Salary and payroll data are out of scope (SRS-ORG-008). `DELETE` is intentionally not offered. Records are deactivated, and history is retained.

### 13.1 Departments

`DepartmentDto`: `{id, name, parentId, status, createdAt, version}`. Hierarchy and depth are **TBD** (SRS-ORG-003). `parentId` is accepted but depth rules are not enforced until decided.

**E021 · `GET /api/v1/departments`** — List departments
- Roles: HR (BRD), ADM (TBD), MGT (TBD) · Permission: `Departments.Read` · Scope: company-wide
- SRS: SRS-FR-009, SRS-ORG-002/003
- Query: Std + `status` (Active, Inactive), `parentId`. `sortBy`: name, createdAt.
- Resp: `200` `PagedList<DepartmentDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E022 · `POST /api/v1/departments`** — Create department
- Roles: HR (BRD) · Permission: `Departments.Manage` · Scope: company-wide
- SRS: SRS-FR-009
- Request: `{"name":"Tax","parentId":null}`
- Validation: name required and unique. `parentId` exists if given.
- Resp: `201` `DepartmentDto`
- Errors: 400, 403, 404, 409 · Idempotency: Optional · Concurrency: N/A

**E023 · `GET /api/v1/departments/{id}`** — Get department
- Roles: as E021 · Permission: `Departments.Read` · Scope: company-wide
- SRS: SRS-FR-009
- Resp: `200` `DepartmentDto`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E024 · `PUT /api/v1/departments/{id}`** — Update department
- Roles: HR · Permission: `Departments.Manage` · Scope: company-wide
- SRS: SRS-FR-009
- Request: `{"name":"...","parentId":"guid or null","version":"..."}`
- Validation: unique name. No cycles in the hierarchy.
- Resp: `200` `DepartmentDto`
- Errors: 400, 403, 404, 409, 422 · Idempotency: N/A · Concurrency: Optional

**E025 · `POST /api/v1/departments/{id}/deactivate`** and **E026 · `POST /api/v1/departments/{id}/activate`** — Change department status
- Roles: HR (BRD) · Permission: `Departments.Manage` · Scope: company-wide
- SRS: SRS-FR-009 (deactivate Confirmed; activate is a Recommendation)
- Request: none
- Validation: deactivation is blocked while Active employees belong to it (soft rule, **TBD**).
- Resp: `200` `DepartmentDto`
- Errors: 403, 404, 422 · Idempotency: N/A · Concurrency: N/A

### 13.2 Employees

`EmployeeDto`: `{id, employeeCode, firstName, lastName, workEmail, phone, departmentId, position, managerEmployeeId, status, hasUserAccount, createdAt, version}`. `managerEmployeeId` (reporting line) is **TBD** (SRS-ORG-007). Salary data is excluded.

**E027 · `GET /api/v1/employees`** — List employees
- Roles: HR (BRD); ADM, MGT, MGR (TBD, MGR needs a lookup to assign tasks) · Permission: `Employees.Read` · Scope: company-wide for HR. Others are TBD (department or manager/team scope).
- SRS: SRS-FR-010/011, SRS-ORG-001..007
- Query: Std + `departmentId`, `status`, `managerEmployeeId`, `hasUserAccount`. `sortBy`: lastName, employeeCode, createdAt. `search`: name, code, email.
- Resp: `200` `PagedList<EmployeeDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E028 · `POST /api/v1/employees`** — Create employee
- Roles: HR (BRD) · Permission: `Employees.Manage` · Scope: company-wide
- SRS: SRS-FR-010, SRS-ORG-002/005/008
- Request: `{"employeeCode":"E-1042","firstName":"Jane","lastName":"Doe","workEmail":"jane@company.example","departmentId":"guid","position":"Accountant","managerEmployeeId":null}`
- Validation: required name, work email and department. Work email and employee code unique. Department exists and is Active.
- Resp: `201` `EmployeeDto` (status Active). Audited (SRS-ORG-008).
- Errors: 400, 403, 404, 409 · Idempotency: Optional · Concurrency: N/A

**E029 · `GET /api/v1/employees/{id}`** — Get employee
- Roles: as E027 · Permission: `Employees.Read` · Scope: as E027
- SRS: SRS-FR-010
- Resp: `200` `EmployeeDto`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E030 · `PUT /api/v1/employees/{id}`** — Update employee
- Roles: HR (BRD) · Permission: `Employees.Manage` · Scope: company-wide
- SRS: SRS-FR-010, SRS-ORG-005/008
- Request: as E028 plus `"version":"..."`. `status` is changed only through the activate/deactivate actions.
- Validation: as E028.
- Resp: `200` `EmployeeDto`. Audited with old/new values.
- Errors: 400, 403, 404, 409 · Idempotency: N/A · Concurrency: Optional

**E031 · `POST /api/v1/employees/{id}/deactivate`**
- Roles: HR (BRD) · Permission: `Employees.Deactivate` · Scope: company-wide
- SRS: SRS-FR-011, SRS-ORG-004/006
- Request: `{"acknowledgeOpenTasks":false}`
- Validation: if the employee has open tasks, the call returns `422` (`details[].code = OPEN_TASKS_EXIST`) with the open-task count unless `acknowledgeOpenTasks` is true. Whether open tasks hard-block deactivation is **TBD** (SRS-ORG-006, "soft block TBD").
- Resp: `200` `EmployeeDto`. The linked user account is also deactivated and its sessions revoked (SRS-ORG-004). Audited.
- Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: N/A

**E032 · `POST /api/v1/employees/{id}/activate`** (**Recommendation**)
- Roles: HR · Permission: `Employees.Deactivate` · Scope: company-wide
- SRS: SRS-ORG-004
- Request: none · Resp: `200` `EmployeeDto`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E033 · `GET /api/v1/employees/{id}/open-tasks`** — Open tasks of an employee (supports reassignment)
- Roles: HR (BRD for deactivation), MGR (own team, TBD) · Permission: `Employees.Read` + `Tasks.Read` · Scope: HR company-wide, MGR manager/team
- SRS: SRS-FR-011, SRS-ORG-006
- Query: Std. `sortBy`: deadline, priority.
- Resp: `200` `PagedList<TaskSummaryDto>`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

---

## 14. CRM APIs

**State models are Proposed (SRS §7).**

| Entity | States | Transitions |
| --- | --- | --- |
| Lead | New, Contacted, Qualified, Disqualified | New→Contacted→Qualified. New/Contacted→Disqualified. Disqualified→Contacted (reopen, **TBD**). |
| Opportunity | Open, Proposal, Negotiation, Won, Lost | Forward stage moves. Open/Proposal/Negotiation→Won/Lost. Won/Lost are terminal. |
| Client | Active, Inactive | Active↔Inactive. |

All CRM roles: Sales (BRD) writes. View access for MGT, FIN, and MGR is TBD per the permission matrix. Ownership-based visibility (`ownerId`) is **TBD** (SRS-CRM-001, SRS-AUTHZ-003). Each status transition is validated server-side, timestamped, and attributed (SRS-CRM-004).

### 14.1 Leads

`LeadDto`: `{id, name, company, email, phone, source, notes, status, disqualificationReason, ownerId, createdAt, version}`.

**E034 · `GET /api/v1/leads`**
- Roles: SAL (BRD); MGT, MGR (TBD) · Permission: `Leads.Read` · Scope: ownership-scoped (TBD)
- SRS: SRS-FR-012/013, SRS-CRM-001
- Query: Std + `status`, `source`, `ownerId`, `createdFrom`, `createdTo`. `sortBy`: name, createdAt, status. `search`: name, company, email, phone.
- Resp: `200` `PagedList<LeadDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E035 · `POST /api/v1/leads`** — Create lead
- Roles: SAL (BRD) · Permission: `Leads.Create` · Scope: creator becomes owner
- SRS: SRS-FR-012, BR-FR-007
- Request: `{"name":"Acme Trading","company":"Acme","email":"info@acme.example","phone":"+000","source":"Referral","notes":"..."}`
- Validation: name and at least one contact field are required. Duplicate detection runs on the identifying attributes. The attributes are **TBD** (SRS-CRM-005).
- Resp: `201` `LeadDto` (status New)
- Errors: 400, 403, 409 (probable duplicate; `details` lists the matching lead ids)
- Idempotency: Optional · Concurrency: N/A

**E036 · `GET /api/v1/leads/{id}`**
- Roles/Scope as E034 · Permission: `Leads.Read` · SRS: SRS-FR-012
- Resp: `200` `LeadDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E037 · `PUT /api/v1/leads/{id}`** — Update lead details (status unchanged)
- Roles: SAL (BRD) · Permission: `Leads.Update` · Scope: ownership (TBD)
- SRS: SRS-FR-012
- Request: as E035 plus `"version":"..."`
- Validation: as E035. Disqualified leads are read-only except reopen (Rec.).
- Resp: `200` `LeadDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: Optional

**E038 · `POST /api/v1/leads/{id}/contact`** — Mark Contacted (New → Contacted)
- Roles: SAL · Permission: `Leads.Update` · Scope: ownership (TBD)
- SRS: SRS-FR-013, SRS-CRM-004
- Request: `{"note":"Called, interested"}` (optional)
- Validation: the current status is New.
- Resp: `200` `LeadDto` · Errors: 403, 404, 422 (invalid transition)
- Idempotency: N/A · Concurrency: Optional

**E039 · `POST /api/v1/leads/{id}/qualify`** — Qualify lead
- Roles: SAL (BRD) · Permission: `Leads.Qualify` · Scope: ownership (TBD)
- SRS: SRS-FR-013, BR-FR-008, EV-01 (LeadQualified)
- Request: `{"note":"Budget confirmed"}` (optional)
- Validation: the current status is Contacted.
- Resp: `200` `LeadDto` (status Qualified). Raises `LeadQualified`.
- Errors: 403, 404, 422 · Idempotency: N/A · Concurrency: Optional

**E040 · `POST /api/v1/leads/{id}/disqualify`**
- Roles: SAL · Permission: `Leads.Qualify` · Scope: ownership (TBD)
- SRS: SRS-FR-013, BR-FR-008
- Request: `{"reason":"No budget"}`
- Validation: reason is required. The current status is New or Contacted.
- Resp: `200` `LeadDto` · Errors: 400, 403, 404, 422
- Idempotency: N/A · Concurrency: Optional

**E041 · `POST /api/v1/leads/{id}/reopen`** — Disqualified → Contacted (**TBD — Requires Architectural/Product Decision**)
- Roles: SAL (TBD) · Permission: `Leads.Update` · Scope: ownership (TBD)
- SRS: SRS-CRM table (marked TBD)
- Request: `{"note":"Re-engaged"}` · Validation: current status is Disqualified.
- Resp: `200` `LeadDto` · Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: Optional
- Note: the endpoint is reserved. Its inclusion depends on resolution of the SRS reopen TBD.

> Leads are never deleted by the API (BRP-05 spirit). No `DELETE /leads/{id}`.

### 14.2 Opportunities

`OpportunityDto`: `{id, leadId, name, expectedValue, serviceInterest[] (serviceIds), stage, lostReason, ownerId, convertedClientId, createdAt, version}`.

**E042 · `GET /api/v1/opportunities`**
- Roles: SAL (BRD); MGT, FIN, MGR (TBD) · Permission: `Opportunities.Read` · Scope: ownership (TBD)
- SRS: SRS-FR-014/015
- Query: Std + `stage`, `leadId`, `ownerId`, `serviceId`, `minValue`, `maxValue`, `createdFrom`, `createdTo`, `isConverted`. `sortBy`: name, expectedValue, createdAt, stage. `search`: name.
- Resp: `200` `PagedList<OpportunityDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E043 · `POST /api/v1/opportunities`** — Create from a Qualified lead
- Roles: SAL (BRD) · Permission: `Opportunities.Create` · Scope: ownership
- SRS: SRS-FR-014, BR-FR-009, BRP-02
- Request: `{"leadId":"guid","name":"Annual audit 2027","expectedValue":120000.00,"serviceInterestIds":["guid"]}`
- Validation: the lead exists and is Qualified. `expectedValue` ≥ 0. Service interest is recorded. At most one open opportunity per lead is **TBD**.
- Resp: `201` `OpportunityDto` (stage Open, linked to the lead)
- Errors: 400, 403, 404, 422 (lead not Qualified)
- Idempotency: Optional · Concurrency: N/A

**E044 · `GET /api/v1/opportunities/{id}`** — Roles/Scope as E042 · `Opportunities.Read` · SRS-FR-014
- Resp: `200` `OpportunityDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E045 · `PUT /api/v1/opportunities/{id}`** — Update details (not stage)
- Roles: SAL · Permission: `Opportunities.Update`
- SRS: SRS-FR-015
- Request: `{"name":"...","expectedValue":0,"serviceInterestIds":["guid"],"version":"..."}`
- Validation: the opportunity is open (not Won/Lost). `expectedValue` ≥ 0.
- Resp: `200` `OpportunityDto` · Errors: 400, 403, 404, 422
- Idempotency: N/A · Concurrency: Optional

**E046 · `POST /api/v1/opportunities/{id}/stage`** — Move stage
- Roles: SAL (BRD) · Permission: `Opportunities.Update` · Scope: ownership
- SRS: SRS-FR-015, BR-FR-010
- Request: `{"stage":"Negotiation","version":"..."}`. Allowed values: Proposal, Negotiation. Won and Lost use their own actions.
- Validation: forward moves only (Proposed model).
- Resp: `200` `OpportunityDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: Optional

**E047 · `POST /api/v1/opportunities/{id}/win`** — Mark Won
- Roles: SAL · Permission: `Opportunities.Update`
- SRS: SRS-FR-015, BR-FR-010, EV-02
- Request: `{"version":"..."}`
- Validation: an open stage. Won requires expected value and service interest (SRS-FR-015).
- Resp: `200` `OpportunityDto` (stage Won). Raises an event.
- Errors: 403, 404, 422 · Idempotency: N/A · Concurrency: Optional

**E048 · `POST /api/v1/opportunities/{id}/lose`** — Mark Lost
- Roles: SAL · Permission: `Opportunities.Update`
- SRS: SRS-FR-015, WF-01
- Request: `{"reason":"Chose a competitor","version":"..."}`
- Validation: reason is required (TBC in the SRS, enforced here as Recommendation). The stage is open.
- Resp: `200` `OpportunityDto` · Errors: 400, 403, 404, 422
- Idempotency: N/A · Concurrency: Optional

**E049 · `GET /api/v1/opportunities/{id}/client-matches`** — Find existing clients matching the opportunity before conversion (**Recommendation**)
- Roles: SAL · Permission: `Opportunities.Convert` · Scope: ownership
- SRS: SRS-FR-016 (alternative flow: matching client found)
- Resp: `200` `ClientMatchDto[]` `{clientId, name, matchedOn[]}`. Matching attributes are **TBD** (SRS-CRM-005).
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E050 · `POST /api/v1/opportunities/{id}/convert-to-client`** — Convert Won opportunity
- Roles: SAL (BRD) · Permission: `Opportunities.Convert` · Scope: ownership (TBD)
- SRS: SRS-FR-016, BR-FR-011, SRS-CRM-002, EV-02, EV-03, SRS-AUD-002
- Request:
```json
{
  "linkToExistingClientId": null,
  "client": { "name": "Acme Trading", "email": "info@acme.example", "phone": "+000", "identifier": "..." },
  "version": "..."
}
```
`linkToExistingClientId` is set when the user chooses an existing match (no duplicate is created). Otherwise `client` creates a new record. The client identifier attribute is **TBD**.
- Validation: the opportunity is Won (422 otherwise). It is not already converted (409). The duplicate client check applies.
- Resp: `201` `ConversionResultDto` `{clientId, opportunityId, clientCreated:boolean}`. The client carries the origin link. Raises `OpportunityConverted` and `ClientCreated`.
- Errors: 400, 403, 404, 409 (already converted or duplicate client), 422 (not Won)
- Idempotency: Optional (conversion is naturally guarded by 409) · Concurrency: Optional (Required Rec.)

### 14.3 Clients

`ClientDto`: `{id, name, identifier, email, phone, address, status, ownerId, originOpportunityId, hasContracts, createdAt, version}`.

**E051 · `GET /api/v1/clients`**
- Roles: SAL (BRD); FIN (view, BRD "Finance (view)"); MGT, MGR (TBD) · Permission: `Clients.Read` · Scope: ownership (TBD)
- SRS: SRS-FR-017, SRS-AUTHZ-005
- Query: Std + `status`, `ownerId`, `createdFrom`, `createdTo`. `sortBy`: name, createdAt. `search`: name, identifier, email.
- Resp: `200` `PagedList<ClientDto>`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E052 · `POST /api/v1/clients`** — Create client directly (CreateClient command)
- Roles: SAL (BRD) · Permission: `Clients.Create`
- SRS: SRS-FR-017, EV-03 ("conversion or direct creation"), SRS-CQRS CreateClient
- Request: `{"name":"Acme Trading","identifier":"...","email":"...","phone":"...","address":"...","originOpportunityId":null}`
- Validation: required fields. A duplicate check applies on identifying attributes (**TBD**). `originOpportunityId`, if given, must be a Won, unconverted opportunity.
- Resp: `201` `ClientDto` (status Active)
- Errors: 400, 403, 404, 409 (duplicate), 422
- Idempotency: Optional · Concurrency: N/A

**E053 · `GET /api/v1/clients/{id}`** — Roles/Scope as E051 · `Clients.Read` · SRS-FR-017
- Resp: `200` `ClientDto` (includes a summary of related counts) · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E054 · `PUT /api/v1/clients/{id}`**
- Roles: SAL (BRD) · Permission: `Clients.Update`
- SRS: SRS-FR-017, BR-FR-012
- Request: `{"name":"...","identifier":"...","email":"...","phone":"...","address":"...","version":"..."}`
- Validation: unique client identifier (**TBD**).
- Resp: `200` `ClientDto`. Audited where financially relevant (**TBD**).
- Errors: 400, 403, 404, 409 · Idempotency: N/A · Concurrency: Optional

**E055 · `POST /api/v1/clients/{id}/activate`** and **E056 · `POST /api/v1/clients/{id}/deactivate`**
- Roles: SAL (BRD) · Permission: `Clients.Update` · Scope: ownership (TBD)
- SRS: SRS-FR-017, SRS-FR-019, BRP-05
- Request: none
- Validation: deactivation of a client with Active contracts is allowed or blocked per policy (**TBD**). New contracts require an Active client (SRS-FR-020).
- Resp: `200` `ClientDto` · Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: N/A

**E057 · `DELETE /api/v1/clients/{id}`** — Delete client (with deletion protection)
- Roles: SAL (TBD) · Permission: `Clients.Delete` · Scope: ownership (TBD)
- SRS: SRS-FR-019, BRP-05 (Proposed), BR-FR-012
- Validation: clients with contracts, invoices, or financial history cannot be deleted. They must be deactivated.
- Resp: `204` (only for clients with no history)
- Errors: 403, 404, 409 (`details[].code = CLIENT_HAS_HISTORY`)
- Idempotency: N/A · Concurrency: N/A

### 14.4 CRM Activities

`CrmActivityDto`: `{id, entityType (Lead, Opportunity, Client), entityId, text, createdBy, createdAt}`. The SRS defines record, history, and view operations. It defines no edit or delete.

**E058 · `POST /api/v1/crm-activities`** — Record activity
- Roles: SAL (BRD) · Permission: `CrmActivities.Create` · Scope: access to the parent record
- SRS: SRS-FR-018, BR-FR-013
- Request: `{"entityType":"Opportunity","entityId":"guid","text":"Sent proposal draft"}`
- Validation: the record exists and is accessible. `text` is required.
- Resp: `201` `CrmActivityDto` · Errors: 400, 403, 404
- Idempotency: Optional · Concurrency: N/A

**E059 · `GET /api/v1/crm-activities`** — Activity history
- Roles: SAL (BRD); MGT (TBD) · Permission: `CrmActivities.Read` · Scope: access to the parent record
- SRS: SRS-FR-018
- Query: Std + `entityType`, `entityId`, `createdBy`, `from`, `to`. `sortBy`: createdAt (default desc).
- Resp: `200` `PagedList<CrmActivityDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E060 · `GET /api/v1/crm-activities/{id}`** — SRS-FR-018 · same roles as E059
- Resp: `200` `CrmActivityDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

---

## 15. Contracts & Services APIs

**Contract lifecycle (Proposed, SRS §7, SRS-FR-022):**

```text
Draft → Active → Suspended ↔ Active
Active → Completed
Active → Terminated
Draft → Terminated (cancel)
```

An approval step is **TBD** (OQ-02, SRS-TBD-15). No approval endpoints are defined. Value or term changes after activation require audit and, if an approval workflow exists, re-approval (**TBD**, SRS-CRM-006).

### 15.1 Service Catalog

`ServiceDto`: `{id, code, name, category (Accounting, Consulting, Tax, Audit), description, status, version}`. Catalog ownership is **TBD** (SRS-FR-023).

**E061 · `GET /api/v1/services`**
- Roles: MGT (BRD), SAL, MGR, FIN (view, TBD) · Permission: `Services.Read` · Scope: company-wide
- SRS: SRS-FR-023, SRS-CRM-007
- Query: Std + `category`, `status`. `sortBy`: name, code. `search`: name, code.
- Resp: `200` `PagedList<ServiceDto>` · Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E062 · `POST /api/v1/services`**
- Roles: MGT (BRD) · Permission: `Services.Manage`
- SRS: SRS-FR-023, BR-FR-017
- Request: `{"code":"TAX-01","name":"Corporate Tax Filing Support","category":"Tax","description":"..."}`
- Validation: unique code and name.
- Resp: `201` `ServiceDto` · Errors: 400, 403, 409
- Idempotency: Optional · Concurrency: N/A

**E063 · `GET /api/v1/services/{id}`** — SRS-FR-023 · as E061 · Resp: `200` `ServiceDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E064 · `PUT /api/v1/services/{id}`** — SRS-FR-023 · Roles: MGT · `Services.Manage`
- Request: as E062 plus `"version":"..."` · Validation: as E062.
- Resp: `200` `ServiceDto` · Errors: 400, 403, 404, 409 · Idempotency: N/A · Concurrency: Optional

**E065 · `POST /api/v1/services/{id}/activate`** and **E066 · `POST /api/v1/services/{id}/deactivate`** (**Recommendation**, status operations)
- Roles: MGT · Permission: `Services.Manage` · SRS: SRS-FR-023
- Request: none · Resp: `200` `ServiceDto`. Deactivation does not affect existing contracted services.
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 15.2 Contracts

`ContractDto`: `{id, contractNumber, clientId, ownerId, title, startDate, endDate, value, terms, status, terminationReason, services[] (ContractedServiceDto), createdAt, version}`. The contract number format is **TBD**.

**E067 · `GET /api/v1/contracts`**
- Roles: SAL (BRD); MGT, FIN, MGR (TBD) · Permission: `Contracts.Read` · Scope: ownership (TBD); FIN/MGT company-wide (TBD)
- SRS: SRS-FR-020/022, SRS-CRM-001
- Query: Std + `clientId`, `status`, `ownerId`, `startFrom`, `startTo`, `endFrom`, `endTo`, `serviceId`. `sortBy`: contractNumber, startDate, endDate, value, createdAt. `search`: contractNumber, title.
- Resp: `200` `PagedList<ContractDto>` (without service detail)
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E068 · `POST /api/v1/contracts`** — Create draft contract
- Roles: SAL (BRD) · Permission: `Contracts.Create` · Scope: ownership
- SRS: SRS-FR-020, SRS-FR-021, SRS-CRM-003, SRS-CQRS CreateContract, BR-FR-014
- Request:
```json
{
  "clientId": "guid",
  "title": "Annual accounting retainer 2027",
  "startDate": "2027-01-01",
  "endDate": "2027-12-31",
  "value": 120000.00,
  "terms": "Net 30",
  "services": [
    { "serviceId": "guid", "description": "Monthly bookkeeping", "price": 10000.00, "billingBasis": "TBD" }
  ]
}
```
- Validation: the client exists and is Active. `startDate` ≤ `endDate`. `value` ≥ 0. The contract belongs to exactly one client. Services are optional at draft, but at least one is required to activate (SRS-CRM-003). `billingBasis` allowed values are **TBD** (OQ-12), and the field is accepted as an opaque string until decided.
- Resp: `201` `ContractDto` (status Draft). Raises `ContractCreated`. Audited.
- Errors: 400, 403, 404, 422 (client inactive, invalid dates)
- Idempotency: Optional · Concurrency: N/A

**E069 · `GET /api/v1/contracts/{id}`** — Roles/Scope as E067 · `Contracts.Read` · SRS-FR-020/022
- Resp: `200` `ContractDto` (with `services[]`) · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E070 · `PUT /api/v1/contracts/{id}`** — Update contract terms
- Roles: SAL (BRD) · Permission: `Contracts.Update`
- SRS: SRS-FR-024, SRS-CRM-006, BR-FR-016
- Request: `{"title":"...","startDate":"...","endDate":"...","value":0,"terms":"...","version":"..."}`
- Validation: dates and value rules as E068. Only Draft or Active contracts. Changes to an Active contract's value or terms are audited with old/new values (SRS-FR-024) and re-approval is **TBD**. `clientId` cannot change.
- Resp: `200` `ContractDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required**

**E071 · `POST /api/v1/contracts/{id}/activate`**
- Roles: SAL, MGT (BRD "Sales/Mgmt") · Permission: `Contracts.ChangeStatus` · Scope: ownership (TBD)
- SRS: SRS-FR-022, SRS-CRM-003, SRS-AUTHZ-009, N-12
- Request: `{"version":"..."}`
- Validation: Draft only. At least one contracted service. Valid dates. The client is Active.
- Resp: `200` `ContractDto`. Raises `ContractStatusChanged` (N-12), audited.
- Errors: 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required**

**E072 · `POST /api/v1/contracts/{id}/suspend`**, **E073 · `POST /api/v1/contracts/{id}/resume`**, **E074 · `POST /api/v1/contracts/{id}/complete`**
- Roles: SAL, MGT (BRD) · Permission: `Contracts.ChangeStatus` · Scope: ownership (TBD)
- SRS: SRS-FR-022, SRS-OPS-011, N-12
- Request: `{"reason":"...","version":"..."}` (`reason` optional, Rec.)
- Validation: suspend: Active → Suspended. Resume: Suspended → Active. Complete: Active → Completed. While Suspended, assignments and tasks cannot be created (SRS-OPS-011).
- Resp: `200` `ContractDto`. Event and notification, audited.
- Errors: 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required**

**E075 · `POST /api/v1/contracts/{id}/terminate`**
- Roles: SAL, MGT · Permission: `Contracts.ChangeStatus`
- SRS: SRS-FR-022, SRS-OPS-011, N-12
- Request: `{"reason":"Client request","version":"..."}`
- Validation: **reason required**. From Draft (cancel) or Active. Terminated is terminal.
- Resp: `200` `ContractDto`. Audited, N-12.
- Errors: 400, 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required**

**E076 · `GET /api/v1/contracts/{id}/history`** — Change history (old/new values, status transitions)
- Roles: SAL (own), MGT, FIN, ADM (reviewer roles TBD) · Permission: `Contracts.ReadHistory` · Scope: as parent contract
- SRS: SRS-FR-024, SRS-AUD-002/003
- Query: Std + `from`, `to`. `sortBy`: occurredAt (default desc).
- Resp: `200` `PagedList<ContractChangeDto>` `{occurredAt, userId, action, oldValues, newValues}`. This is a contract-scoped view over the audit trail (§27).
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 15.3 Contracted Services

`ContractedServiceDto`: `{id, contractId, serviceId, serviceName, description, price, billingBasis, status (Pending, InProgress, Completed, Cancelled), version}`. Status progression is system-driven from assignment progress (SRS §7).

**E077 · `GET /api/v1/contracts/{contractId}/services`**
- Roles/Scope as E067 · Permission: `Contracts.Read` · SRS: SRS-FR-021, SRS-CRM-007
- Resp: `200` `ContractedServiceDto[]` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E078 · `POST /api/v1/contracts/{contractId}/services`** — Add contracted service
- Roles: SAL (BRD) · Permission: `ContractedServices.Manage`
- SRS: SRS-FR-021, BR-FR-015
- Request: `{"serviceId":"guid","description":"...","price":0,"billingBasis":"TBD"}`
- Validation: the contract is Draft (SRS-FR-021 precondition). The service exists and is Active. `price` ≥ 0.
- Resp: `201` `ContractedServiceDto` · Errors: 400, 403, 404, 422
- Idempotency: Optional · Concurrency: Contract version Optional

**E079 · `GET /api/v1/contracts/{contractId}/services/{contractedServiceId}`** — SRS-FR-021
- Resp: `200` `ContractedServiceDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E080 · `PUT /api/v1/contracts/{contractId}/services/{contractedServiceId}`**
- Roles: SAL · Permission: `ContractedServices.Manage` · SRS: SRS-FR-021, SRS-CRM-006
- Request: `{"description":"...","price":0,"billingBasis":"TBD","version":"..."}`
- Validation: only on a Draft contract. Changes on Active contracts are **TBD** (SRS-CRM-006).
- Resp: `200` `ContractedServiceDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: Optional

**E081 · `DELETE /api/v1/contracts/{contractId}/services/{contractedServiceId}`**
- Roles: SAL · Permission: `ContractedServices.Manage` · SRS: SRS-FR-021
- Validation: the contract is Draft and no assignment references the service.
- Resp: `204` · Errors: 403, 404, 409, 422
- Idempotency: N/A · Concurrency: N/A

**E082 · `POST /api/v1/contracts/{contractId}/services/{contractedServiceId}/cancel`** (**Recommendation**)
- Roles: SAL, MGT (TBD) · Permission: `ContractedServices.Manage` · SRS: SRS-CRM table (state Cancelled)
- Request: `{"reason":"...","version":"..."}`
- Validation: the service is Pending or InProgress. Open assignments must be cancelled first (422).
- Resp: `200` `ContractedServiceDto` · Audited.
- Errors: 400, 403, 404, 422 · Idempotency: N/A · Concurrency: Optional

---

## 16. Assignments & Tasks APIs

Flow: Contracted Service → Assignment → Manager → Employee → Task. Assignments can be created only from services on an **Active** contract and never for Suspended or Terminated contracts (SRS-FR-025, SRS-OPS-011, BRP-03). Who may create assignments is **TBD** (OQ-13): Management, Sales, or Manager are candidates.

**Assignment statuses (Proposed):** Created, InProgress, OnHold, Completed, Cancelled. The trigger that moves Created → InProgress (for example, the first task started) is **TBD** and is system-driven. No client endpoint is defined.

### 16.1 Assignments

`AssignmentDto`: `{id, contractId, contractedServiceId, clientId, managerEmployeeId, title, dueDate, status, progress, billableReady, createdAt, version}`. `progress` is derived (SRS-OPS-007, method **TBD**: count-based or effort-weighted). `billableReady` is set on completion (SRS-FR-032).

**E083 · `GET /api/v1/assignments`**
- Roles: MGR (BRD), MGT (view TBD), FIN (billing-ready view TBD) · Permission: `Assignments.Read` · Scope: MGR own assignments, others TBD
- SRS: SRS-FR-025, 026, 031, 032
- Query: Std + `status`, `managerEmployeeId`, `contractId`, `clientId`, `billableReady`, `dueFrom`, `dueTo`. `sortBy`: dueDate, createdAt, status, progress. `search`: title.
- Resp: `200` `PagedList<AssignmentDto>` · Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E084 · `POST /api/v1/assignments`** — Create assignment
- Roles: MGT (BRD); SAL, MGR (TBD) · Permission: `Assignments.Create`
- SRS: SRS-FR-025, SRS-OPS-001/011, BR-FR-018/019, EV-06
- Request: `{"contractedServiceId":"guid","managerEmployeeId":"guid","title":"Q1 bookkeeping","dueDate":"2027-03-31"}`
- Validation: the contract is Active. The contracted service belongs to it and has no conflicting assignment (grouping several services in one assignment is **TBD**). The manager is an Active employee with the manager role.
- Resp: `201` `AssignmentDto` (status Created). Raises `AssignmentCreated` (N-01 to the manager, N-13). Audited.
- Errors: 400, 403, 404, 422 (contract not Active, manager not eligible), 409 (service already assigned)
- Idempotency: Optional · Concurrency: N/A

**E085 · `GET /api/v1/assignments/{id}`** — Roles/Scope as E083 · `Assignments.Read` · SRS-FR-025
- Resp: `200` `AssignmentDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E086 · `POST /api/v1/assignments/{id}/assign-manager`** — Assign / reassign accountable manager
- Roles: MGT (BRD) · Permission: `Assignments.AssignManager`
- SRS: SRS-FR-026, BR-FR-019, N-01, N-13
- Request: `{"managerEmployeeId":"guid","version":"..."}`
- Validation: the manager is an Active employee with the manager role. Exactly one accountable manager.
- Resp: `200` `AssignmentDto`. The new manager is notified (N-01). The previous manager notification is **TBD**. Audited.
- Errors: 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required** (Rec.)

**E087 · `POST /api/v1/assignments/{id}/hold`**, **E088 · `POST /api/v1/assignments/{id}/resume`**, **E089 · `POST /api/v1/assignments/{id}/cancel`**
- Roles: MGR (own), MGT · Permission: `Assignments.ChangeStatus` · Scope: manager/team
- SRS: SRS-OPS-002, N-13
- Request: `{"reason":"...","version":"..."}` (`reason` required for cancel, optional otherwise, Rec.)
- Validation: hold: Created/InProgress → OnHold. Resume: OnHold → InProgress. Cancel: not Completed. Cancelling requires that no task remains open or that tasks be cancelled (422).
- Resp: `200` `AssignmentDto`. N-13, audited.
- Errors: 400, 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required** (Rec.)

**E090 · `POST /api/v1/assignments/{id}/complete`** — Complete assignment
- Roles: MGR (BRD) · Permission: `Assignments.Complete` · Scope: manager/team (own assignment)
- SRS: SRS-FR-032, SRS-OPS-010, BR-FR-025, EV-09
- Request: `{"version":"..."}`
- Validation: all tasks are Completed or Cancelled. At least one task is Completed.
- Resp: `200` `AssignmentDto` (status Completed, `billableReady=true`). Raises `AssignmentCompleted` (N-13 and Finance, **TBD**). The billing trigger is **TBD** (OQ-12).
- Errors: 403, 404, 409, 422 (open tasks remain) · Idempotency: N/A · Concurrency: **Required**

**E091 · `GET /api/v1/assignments/{id}/progress`** — Progress derived from tasks
- Roles: MGR (own), MGT (TBD) · Permission: `Assignments.Read` · Scope: manager/team
- SRS: SRS-FR-031, SRS-OPS-007, BR-FR-024
- Resp: `200` `AssignmentProgressDto` `{assignmentId, progress, taskCounts:{ToDo,InProgress,Blocked,Completed,Cancelled}, calculationMethod:"TBD"}`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 16.2 Tasks

**Task statuses (Proposed):** To Do → In Progress → Completed. In Progress ↔ Blocked. Any open → Cancelled. Completed → In Progress (rework) by Manager only (SRS-OPS-004). `TaskDto`: `{id, assignmentId, title, description, priority (Low, Medium, High, Urgent), deadline, status, assigneeEmployeeId, createdBy, createdAt, version}`. Employees update only their own tasks. Managers update tasks within their assignments (SRS-OPS-008). One primary assignee (BRP-04, Proposed).

**E092 · `GET /api/v1/tasks`** — Tasks within the caller's scope
- Roles: EMP (own, BRD), MGR (own assignments, BRD), MGT (view TBD) · Permission: `Tasks.Read` · Scope: EMP self, MGR manager/team, MGT TBD
- SRS: SRS-FR-027..029, 030, SRS-OPS-008, SRS-API-007
- Query: Std + `assignmentId`, `assigneeEmployeeId`, `status`, `priority`, `deadlineFrom`, `deadlineTo`, `overdue` (bool). `sortBy`: deadline, priority, status, createdAt. `search`: title. An out-of-scope filter value → `403`.
- Resp: `200` `PagedList<TaskDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E093 · `POST /api/v1/tasks`** — Create task
- Roles: MGR (BRD) · Permission: `Tasks.Create` · Scope: manager of the assignment
- SRS: SRS-FR-027, SRS-OPS-003/011, BR-FR-020/021
- Request: `{"assignmentId":"guid","title":"Reconcile bank statements","description":"...","priority":"High","deadline":"2027-02-15"}`
- Validation: the assignment is active and its contract is not Suspended/Terminated. Title, priority and deadline are required. Deadline ≥ today. Deadline within the assignment period is **TBD**. The caller is the accountable manager.
- Resp: `201` `TaskDto` (status To Do, unassigned). Assigning is a separate action.
- Errors: 400, 403, 404, 422 · Idempotency: Optional · Concurrency: N/A

**E094 · `GET /api/v1/tasks/{id}`** — Roles/Scope as E092 · `Tasks.Read` · SRS-FR-027..029
- Resp: `200` `TaskDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E095 · `PUT /api/v1/tasks/{id}`** — Update task details
- Roles: MGR · Permission: `Tasks.Update` · Scope: manager of the assignment
- SRS: SRS-FR-027, SRS-OPS-003/008
- Request: `{"title":"...","description":"...","priority":"Medium","deadline":"2027-02-20","version":"..."}`
- Validation: as E093. Completed or Cancelled tasks are read-only.
- Resp: `200` `TaskDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required**

**E096 · `POST /api/v1/tasks/{id}/assign`** — Assign / reassign task
- Roles: MGR (BRD) · Permission: `Tasks.Assign` · Scope: manager of the assignment
- SRS: SRS-FR-028, BR-FR-020, EV-07, N-02
- Request: `{"assigneeEmployeeId":"guid","version":"..."}`
- Validation: the employee is Active (422 otherwise). The task is open. One primary assignee. The manager owns the assignment (403 otherwise).
- Resp: `200` `TaskDto`. Raises `TaskAssigned`. N-02 goes to the employee. Notification of the previous assignee on reassignment is **TBD**. Audited.
- Errors: 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required**

**E097 · `POST /api/v1/tasks/{id}/status`** — Change task status
- Roles: EMP (own task), MGR (own assignment) (BRD) · Permission: `Tasks.UpdateStatus` · Scope: EMP self, MGR manager/team
- SRS: SRS-FR-029, SRS-OPS-004/008, BR-FR-022, N-03, N-06
- Request: `{"status":"InProgress","reason":"...","version":"..."}`. Allowed values: ToDo, InProgress, Blocked, Completed, Cancelled.
- Validation: the transition is valid per the Proposed model (422). Only the assignee or the manager. Rework (Completed → InProgress) requires the manager. A completion rule tied to a deliverable is **TBD**. `reason` is required for Blocked and Cancelled (Rec.).
- Resp: `200` `TaskDto`. Raises `TaskStatusChanged` or `TaskCompleted`, N-03/N-06, and updates assignment progress. The status history is recorded.
- Errors: 400, 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required**

**E098 · `GET /api/v1/tasks/{id}/status-history`**
- Roles/Scope as E092 · Permission: `Tasks.Read` · SRS: SRS-FR-029, §20 (TaskStatusChanged, "Status history")
- Query: Std. `sortBy`: occurredAt.
- Resp: `200` `PagedList<TaskStatusChangeDto>` `{occurredAt, userId, fromStatus, toStatus, reason}`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 16.3 Workload & Performance

**E099 · `GET /api/v1/workload`** — Workload per employee
- Roles: MGR (BRD), MGT (TBD) · Permission: `Workload.Read` · Scope: manager/team
- SRS: SRS-FR-030, SRS-OPS-006, BR-FR-023
- Query: `employeeId`, `assignmentId`, `status`, `from`, `to`, `page`, `pageSize`. `sortBy`: openTaskCount, employeeName. The effort estimate attribute is **TBD**, so workload is currently count and status based.
- Resp: `200` `PagedList<EmployeeWorkloadDto>` `{employeeId, openTasks, overdueTasks, tasksByStatus}`
- Errors: 403 · Idempotency: N/A · Concurrency: N/A

**E100 · `GET /api/v1/performance/employees/{employeeId}`** — Employee/task performance (Could Have)
- Roles: MGR (BRD) · Permission: `Performance.Read` · Scope: manager/team
- SRS: SRS-FR-070, BR-FR-061
- Query: `from`, `to`
- Resp: `200` `EmployeePerformanceDto` `{employeeId, completedTasks, onTimeRate, overdueTasks, loggedHours}`. The exact metric definitions are **TBD**. Timesheet data is included only where timesheets apply (OQ-03).
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

---

## 17. Documents APIs

File storage is **TBD — File Storage Strategy** (SRS-DOC-002). Storage sits behind an Infrastructure abstraction. The API exposes only metadata and a content stream, and no storage-provider detail. Document versioning is **TBD** (SRS-DOC-005), so no version endpoints exist. Access derives from the parent entity's authorization plus an explicit permission (SRS-DOC-003).

`DocumentDto`: `{id, name, category, contentType, sizeBytes, uploadedBy, uploadedAt, description, associations[{associationId, entityType, entityId}], isDeleted}`. Association entity types: Task, Assignment, Contract, Client, Expense (the full list is **TBD**, SRS-DOC-001).

**E101 · `POST /api/v1/documents`** — Upload document (`multipart/form-data`)
- Roles: EMP (own tasks, BRD), MGR, FIN · Permission: `Documents.Upload` · Scope: access to the parent entity
- SRS: SRS-FR-033, SRS-FR-050, SRS-DOC-001/003/004/006, BR-FR-026
- Form fields: `file` (binary, required), `entityType`, `entityId`, `category` (optional), `description` (optional)
- Validation: the parent exists and the caller has access. Allowed types and maximum size are **TBD** (SRS-DOC-004). Content-type is verified. Executables are rejected. Malware scanning is **TBD**. Expense receipts are restricted to FIN/MGT.
- Resp: `201` `DocumentDto`. Audited (SRS-DOC-006).
- Errors: 400 (invalid or empty file, unsupported type), 403, 404 (parent not found), 422 (size or type rule). A `413`-style size rejection is returned as `422`.
- Idempotency: Optional · Concurrency: N/A

**E102 · `GET /api/v1/documents`** — List documents of an entity
- Roles: authorized users of the parent entity · Permission: `Documents.Read` · Scope: parent entity authorization
- SRS: SRS-FR-034, SRS-DOC-001/003
- Query: Std + `entityType`, `entityId` (**both required** to avoid unscoped listing, Rec.), `category`, `uploadedBy`, `from`, `to`. `sortBy`: uploadedAt, name, sizeBytes. `search`: name.
- Resp: `200` `PagedList<DocumentDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E103 · `GET /api/v1/documents/{id}`** — Metadata
- Roles/Scope as E102 · `Documents.Read` · SRS: SRS-FR-034, SRS-DOC-001/003
- Resp: `200` `DocumentDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E104 · `PUT /api/v1/documents/{id}`** — Update metadata (name, category, description) (**Recommendation**)
- Roles: uploader, MGR, ADM (TBD, SRS-DOC-007) · Permission: `Documents.Manage`
- SRS: SRS-DOC-001, SRS-DOC-007
- Request: `{"name":"...","category":"...","description":"..."}`
- Resp: `200` `DocumentDto` · Errors: 400, 403, 404
- Idempotency: N/A · Concurrency: Optional

**E105 · `GET /api/v1/documents/{id}/content`** — Download / view file
- Roles/Scope as E102 · Permission: `Documents.Read`
- SRS: SRS-FR-034, SRS-DOC-003/006
- Resp: `200` file stream with `Content-Type`, `Content-Disposition`, `X-Content-Type-Options: nosniff`. Download of sensitive categories is audited.
- Errors: 403 (access follows the parent), 404 · Idempotency: N/A · Concurrency: N/A

**E106 · `DELETE /api/v1/documents/{id}`** — Soft-delete
- Roles: uploader, MGR, ADM per permission (**TBD**, SRS-DOC-007) · Permission: `Documents.Delete` · Scope: parent entity authorization
- SRS: SRS-DOC-006/007
- Validation: soft delete only. Documents attached to financial records may be restricted. Retention is **TBD**.
- Resp: `204`. Audited.
- Errors: 403, 404, 409 (protected) · Idempotency: N/A · Concurrency: N/A

**E107 · `POST /api/v1/documents/{id}/associations`** — Associate with another entity (**Recommendation**)
- Roles: as E101 · Permission: `Documents.Upload` · Scope: access to both parents
- SRS: SRS-DOC-001 ("one or more business entities")
- Request: `{"entityType":"Assignment","entityId":"guid"}`
- Resp: `201` `DocumentDto` · Errors: 400, 403, 404, 409 (already associated)
- Idempotency: Optional · Concurrency: N/A

**E108 · `DELETE /api/v1/documents/{id}/associations/{associationId}`** — Remove association (**Recommendation**)
- Roles/Permission: as E107 · SRS: SRS-DOC-001
- Validation: the last association cannot be removed. Delete the document instead (422).
- Resp: `204` · Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: N/A

---

## 18. Timesheets APIs

Applicability is **TBD** (OQ-03, BRP-09): timesheets may be required only for time-based services. The approval workflow is **TBD** (OQ-02, SRS-TBD-15). SRS-FR-036 is Could Have, so the approve/reject endpoints are conditional on that decision. `TimesheetEntryDto`: `{id, employeeId, taskId, assignmentId, workDate, hours, notes, status (Draft, Submitted, Approved, Rejected), reviewedBy, reviewedAt, rejectionReason, version}`. The `Approved/Rejected` statuses are TBD with the workflow.

**E109 · `POST /api/v1/timesheets`** — Create entry
- Roles: EMP (BRD) · Permission: `Timesheets.Create` · Scope: self
- SRS: SRS-FR-035, BR-FR-028
- Request: `{"taskId":"guid","workDate":"2026-10-06","hours":4.5,"notes":"Reconciliation"}`
- Validation: the task is assigned to the caller. Hours > 0. The maximum per day is **TBD**. The date is not in the future.
- Resp: `201` `TimesheetEntryDto` (status Draft)
- Errors: 400, 403, 404, 422 · Idempotency: Optional · Concurrency: N/A

**E110 · `GET /api/v1/timesheets`** — List entries (own by default)
- Roles: EMP (own, BRD), MGR (team, review TBD), FIN (view TBD) · Permission: `Timesheets.Read` · Scope: EMP self, MGR manager/team, FIN TBD
- SRS: SRS-FR-035/036
- Query: Std + `employeeId`, `taskId`, `assignmentId`, `status`, `from`, `to`. `sortBy`: workDate, createdAt, status.
- Resp: `200` `PagedList<TimesheetEntryDto>` · Errors: 403
- Idempotency: N/A · Concurrency: N/A

**E111 · `GET /api/v1/timesheets/{id}`** — SRS-FR-035 · as E110
- Resp: `200` `TimesheetEntryDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E112 · `PUT /api/v1/timesheets/{id}`** — Update Draft entry
- Roles: EMP (owner) · Permission: `Timesheets.Create` · Scope: self
- SRS: SRS-FR-035
- Request: `{"workDate":"...","hours":0,"notes":"...","version":"..."}`
- Validation: as E109. Only Draft (or Rejected) entries.
- Resp: `200` `TimesheetEntryDto` · Errors: 400, 403, 404, 422
- Idempotency: N/A · Concurrency: Optional

**E113 · `POST /api/v1/timesheets/{id}/submit`**
- Roles: EMP (owner) · Permission: `Timesheets.Submit` · Scope: self
- SRS: SRS-FR-035 (Draft/Submitted)
- Request: `{"version":"..."}` · Validation: status is Draft.
- Resp: `200` `TimesheetEntryDto` · Errors: 403, 404, 422
- Idempotency: N/A · Concurrency: Optional

**E114 · `POST /api/v1/timesheets/{id}/approve`** and **E115 · `POST /api/v1/timesheets/{id}/reject`** (**TBD workflow**)
- Roles: MGR (BRD "Review timesheet") · Permission: `Timesheets.Review` · Scope: manager/team
- SRS: SRS-FR-036, BR-FR-029, SRS-TBD-15
- Request: approve `{"version":"..."}`. Reject `{"reason":"...","version":"..."}`.
- Validation: status is Submitted. Reject requires a reason.
- Resp: `200` `TimesheetEntryDto`. Approved entries become usable for billing. Audit of approval is TBC.
- Errors: 400, 403, 404, 422 · Idempotency: N/A · Concurrency: Optional

---

## 19. Invoice APIs

**Statuses (SRS-INV-006):** Draft, Issued, PartiallyPaid, Paid, Overdue, Cancelled. **Draft** is editable. **Issued** cannot be silently edited (BRP-07, Proposed). `PartiallyPaid`, `Paid`, and `Overdue` are derived from payments and the due date and are never set by clients. Overdue is also set by the scheduled system job (SRS-FR-044, §1 N/A).

`InvoiceDto`:
```json
{
  "id": "guid", "invoiceNumber": "TBD-format", "clientId": "guid",
  "contractId": "guid", "contractedServiceId": "guid", "assignmentId": "guid",
  "issueDate": null, "dueDate": "2026-11-15",
  "subtotal": 7500.00, "taxAmount": 750.00, "discountAmount": 250.00, "total": 8000.00,
  "totalPaid": 0.00, "remainingBalance": 8000.00,
  "status": "Draft",
  "lines": [ { "id": "guid", "description": "Monthly bookkeeping", "quantity": 3, "unitPrice": 2500.00, "lineAmount": 7500.00, "serviceId": "guid", "timesheetId": null, "taskId": null } ],
  "createdAt": "2026-10-07T09:00:00Z", "version": "..."
}
```
Server-computed and read-only: `invoiceNumber`, `subtotal`, `total`, `totalPaid`, `remainingBalance`, `status`, `lineAmount`. The tax model (rate/amount, inclusive/exclusive, per line or per invoice), the rounding policy, and the currency are **TBD** (OQ-16, SRS-INV-002/003/004). This specification uses invoice-level `taxAmount` and `discountAmount` as a **Recommendation** (SRS-INV-003). The invoice number format and gaps policy are **TBD** (SRS-INV-010).

**E116 · `GET /api/v1/invoices`**
- Roles: FIN (BRD), MGT (view, BRD); SAL, MGR (invoice status for their clients/assignments, TBD) · Permission: `Invoices.Read` · Scope: FIN/MGT company-wide; SAL/MGR TBD
- SRS: SRS-FR-037, 040, 043, SRS-AUTHZ-005, SRS-API-004/005
- Query: Std + `status`, `clientId`, `contractId`, `assignmentId`, `issueFrom`, `issueTo`, `dueFrom`, `dueTo`, `overdue` (bool), `minTotal`, `maxTotal`. `sortBy`: invoiceNumber, issueDate, dueDate, total, remainingBalance, createdAt. `search`: invoiceNumber, client name.
- Resp: `200` `PagedList<InvoiceSummaryDto>` (no lines)
- Errors: 400, 403 · Idempotency: N/A · Concurrency: N/A

**E117 · `POST /api/v1/invoices`** — Create draft invoice
- Roles: FIN (BRD) · Permission: `Invoices.Create` · Scope: company-wide
- SRS: SRS-FR-037, 038, SRS-INV-001..005, SRS-API-009, SRS-CQRS CreateInvoice, BR-FR-030, EV-10
- Headers: `Idempotency-Key` (**required**)
- Request:
```json
{
  "clientId": "guid",
  "contractId": "guid",
  "contractedServiceId": "guid",
  "assignmentId": "guid",
  "dueDate": "2026-11-15",
  "taxAmount": 750.00,
  "discountAmount": 250.00,
  "lines": [
    { "description": "Monthly bookkeeping", "quantity": 3, "unitPrice": 2500.00, "serviceId": "guid", "timesheetId": null, "taskId": null }
  ]
}
```
- Validation: at least one line (SRS-FR-037). The client exists. A contract or service reference is required (SRS-FR-037 precondition). Amounts ≥ 0. Quantity > 0. `discountAmount` ≤ subtotal + tax. Total ≥ 0. Client-supplied totals are rejected (400). The contract is Active (**TBC**).
- Resp: `201` `InvoiceDto` (status Draft, totals computed). Raises `InvoiceCreated` (N-07). Audited.
- Errors: 400, 403, 404, 409 (idempotency key reused with a different payload), 422
- Idempotency: **Required** · Concurrency: N/A

**E118 · `GET /api/v1/invoices/{id}`** — Roles/Scope as E116 · `Invoices.Read` · SRS: SRS-FR-037/040/043
- Resp: `200` `InvoiceDto` (totals, lines, `totalPaid`, `remainingBalance`, `status`, `version`)
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E119 · `PUT /api/v1/invoices/{id}`** — Update Draft invoice header
- Roles: FIN · Permission: `Invoices.Update` · Scope: company-wide
- SRS: SRS-FR-037/038, SRS-INV-006, BRP-07
- Request: `{"dueDate":"...","taxAmount":0,"discountAmount":0,"contractId":"guid","contractedServiceId":"guid","assignmentId":"guid","version":"..."}`
- Validation: Draft only (422 otherwise; issued invoices are corrected via cancel/credit). Totals are recomputed by the backend.
- Resp: `200` `InvoiceDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required**

**E120 · `POST /api/v1/invoices/calculate`** — Preview totals without persisting (**Recommendation**)
- Roles: FIN · Permission: `Invoices.Create` · Scope: company-wide
- SRS: SRS-FR-038, SRS-INV-003/005, BRU-02
- Request: `{"taxAmount":0,"discountAmount":0,"lines":[{"quantity":3,"unitPrice":2500.00}]}`
- Resp: `200` `InvoiceTotalsDto` `{subtotal, taxAmount, discountAmount, total, lineAmounts[]}`. Nothing is stored.
- Errors: 400, 422 (discount exceeds subtotal + tax)
- Idempotency: Not applicable · Concurrency: N/A

**E121 · `GET /api/v1/invoices/{id}/lines`**
- Roles/Scope as E116 · Permission: `Invoices.Read` · SRS: SRS-INV-002
- Resp: `200` `InvoiceLineDto[]` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E122 · `POST /api/v1/invoices/{id}/lines`** — Add line (Draft only)
- Roles: FIN · Permission: `Invoices.Update`
- SRS: SRS-INV-002, SRS-FR-037/038
- Request: `{"description":"...","quantity":1,"unitPrice":0,"serviceId":"guid","timesheetId":null,"taskId":null,"version":"..."}`
- Validation: Draft only. Quantity > 0. `unitPrice` ≥ 0. Linked service/timesheet/task exist. The discount rule is re-checked after recalculation.
- Resp: `201` `InvoiceDto` (recomputed) · Errors: 400, 403, 404, 409, 422
- Idempotency: Optional · Concurrency: **Required**

**E123 · `PUT /api/v1/invoices/{id}/lines/{lineId}`** — Update line (Draft only)
- Roles/Permission: as E122 · SRS: SRS-INV-002
- Request: as E122 · Resp: `200` `InvoiceDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required**

**E124 · `DELETE /api/v1/invoices/{id}/lines/{lineId}`** — Remove line (Draft only)
- Roles/Permission: as E122 · SRS: SRS-INV-002
- Validation: at least one line must remain (422).
- Resp: `200` `InvoiceDto` (recomputed) · Errors: 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required**

**E125 · `POST /api/v1/invoices/{id}/issue`** — Issue invoice
- Roles: FIN (BRD) · Permission: `Invoices.Issue` · Scope: company-wide
- SRS: SRS-FR-039, 040, SRS-INV-006/007/011/012, SRS-INT-001, BRP-07, BR-FR-032, EV-10
- Headers: `Idempotency-Key` (required, Rec.)
- Request: `{"issueDate":"2026-10-07","dueDate":"2026-11-15","version":"..."}`
- Validation: Draft only. At least one line. `dueDate` ≥ `issueDate` (required at issue). Totals valid. The invoice is locked against edits after issue.
- Resp: `200` `InvoiceDto` (status Issued). The journal entry is created per accounting policy (**TBD**, OQ-11, SRS-INV-012) in the same atomic unit. Raises `InvoiceIssued`, N-07/N-08. Audited.
- Errors: 400, 403, 404, 409, 422
- Idempotency: **Required** (Rec.) · Concurrency: **Required**

**E126 · `POST /api/v1/invoices/{id}/cancel`** — Cancel invoice
- Roles: FIN · Permission: `Invoices.Cancel` · Scope: company-wide
- SRS: SRS-FR-041, SRS-AUTHZ-009, BR-FR-037, BRP-07, N-08
- Headers: `Idempotency-Key` (required, Rec.)
- Request: `{"reason":"Issued in error","version":"..."}`
- Validation: **reason required**. The invoice is Issued. Cancelling when payments exist without reversal is blocked (**TBD**, SRS-FR-041), and until decided it returns 422. Draft cancellation/discard is **TBD**. An accounting reversal is created per policy.
- Resp: `200` `InvoiceDto` (status Cancelled). Traceable and audited.
- Errors: 400, 403, 404, 409, 422
- Idempotency: **Required** (Rec.) · Concurrency: **Required**

**E127 · `POST /api/v1/invoices/{id}/credit`** — Credit an issued invoice (**policy TBD**)
- Roles: FIN · Permission: `Invoices.Credit` · Scope: company-wide
- SRS: SRS-FR-041, SRS-INV-011, BR-FR-037 (credit policy TBC)
- Headers: `Idempotency-Key` (required, Rec.)
- Request: `{"reason":"Service not delivered","amount":1000.00,"version":"..."}`
- Validation: reason required. The invoice is Issued, PartiallyPaid, or Overdue. `amount` > 0 and ≤ remaining balance. Whether a credit is partial or full, and whether it is stored as a credit note or an adjustment line, is **TBD — Requires Architectural/Product Decision**.
- Resp: `200` `InvoiceDto` (reduced `remainingBalance`; `status` re-derived) plus `creditReference`. Audited, and accounting impact per policy.
- Errors: 400, 403, 404, 409, 422
- Idempotency: **Required** (Rec.) · Concurrency: **Required**

**E128 · `GET /api/v1/invoices/{id}/balance`** — Status and remaining balance
- Roles/Scope as E116 · Permission: `Invoices.Read` · SRS: SRS-FR-040/043, SRS-INV-008, BRU-03
- Resp: `200` `InvoiceBalanceDto` `{invoiceId, total, totalPaid, remainingBalance, status, dueDate, daysOverdue, version}`. `remainingBalance` = total − Σ valid payments. It is never editable.
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E129 · `GET /api/v1/invoices/{id}/journal-entries`** — Accounting traceability of an invoice (**Recommendation**)
- Roles: FIN, MGT (view, BRD) · Permission: `JournalEntries.Read` · Scope: company-wide
- SRS: SRS-FR-059, SRS-INT-005, BRU-06
- Resp: `200` `JournalEntrySummaryDto[]` (entries whose source is this invoice or its payments)
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

> Invoice payments are in §20 (`POST` and `GET /invoices/{id}/payments`).
> **TBD:** discard/deletion of Draft invoices is not defined. No `DELETE /invoices/{id}` is offered.

---

## 20. Payment APIs

**Payment statuses (SRS-PAY-003, proposed):** Recorded, Reversed. Original payments are never deleted. A reversal creates a compensating record (SRS-FR-045). `PaymentDto`: `{id, invoiceId, amount, paymentDate, method, reference, status, recordedBy, recordedAt, journalEntryId, reversalOfPaymentId, version}`. The payment method list is **TBD** (SRS-PAY-002). The overpayment policy is **TBD** (SRS-INV-009, SRS-TBD-07). This specification applies BRP-06 (Proposed): payments over the remaining balance are rejected.

**E130 · `POST /api/v1/invoices/{invoiceId}/payments`** — Record payment
- Roles: FIN (BRD) · Permission: `Payments.Record` · Scope: company-wide
- SRS: SRS-FR-042, 043, SRS-PAY-001/002/004/005/006/007/008/009, SRS-INV-008/009, SRS-INT-001/006, SRS-API-009, BR-FR-033/034, EV-11, SRS-FR §3.14 flow
- Path: `invoiceId` (Guid, required)
- Headers: `Idempotency-Key` (**required**)
- Request:
```json
{
  "amount": 5000.00,
  "paymentDate": "2026-10-07",
  "method": "BankTransfer",
  "reference": "TRX-001"
}
```
`method` allowed values are **TBD** (SRS-PAY-002).
- Validation: `amount` > 0 (400). The invoice is Issued, PartiallyPaid, or Overdue (Draft, Cancelled, and Paid are rejected with 422, SRS-PAY-008). `amount` ≤ remaining balance (422, BRP-06, overpayment policy TBD). `paymentDate` is not in the future (TBC). The idempotency key is required.
- Resp: `201` `PaymentResultDto`
```json
{
  "data": {
    "payment": { "id": "guid", "invoiceId": "guid", "amount": 5000.00, "paymentDate": "2026-10-07", "method": "BankTransfer", "reference": "TRX-001", "status": "Recorded", "journalEntryId": "guid" },
    "invoice": { "total": 7500.00, "totalPaid": 5000.00, "remainingBalance": 2500.00, "status": "PartiallyPaid", "version": "..." }
  },
  "message": null,
  "correlationId": "guid"
}
```
- Atomicity: payment, balance/status recalculation, journal entry per policy (account mapping **TBD**, OQ-11, SRS-PAY-007), and audit commit as one unit (SRS-PAY-004). `PaymentReceived` and notifications N-08/N-09 are raised only after commit.
- Errors: 400 (amount ≤ 0, missing key), 403, 404, 409 (concurrency conflict, idempotency reuse), 422 (invalid invoice state, exceeds balance)
- Idempotency: **Required** · Concurrency: **Required** (applies to the invoice; the server guarantees atomic balance integrity)

**E131 · `GET /api/v1/invoices/{invoiceId}/payments`** — Payments of an invoice
- Roles: FIN (BRD), MGT (view, BRD) · Permission: `Payments.Read` · Scope: company-wide
- SRS: SRS-FR-042, SRS-PAY-001
- Query: Std + `status`, `from`, `to`. `sortBy`: paymentDate, recordedAt, amount.
- Resp: `200` `PagedList<PaymentDto>` · Errors: 403, 404
- Idempotency: N/A · Concurrency: N/A

**E132 · `GET /api/v1/payments`** — List payments across invoices (**Recommendation**; supports the Finance dashboard and cash review)
- Roles: FIN, MGT (view) · Permission: `Payments.Read` · Scope: company-wide
- SRS: SRS-FR-042, §17 Finance dashboard ("recent payments")
- Query: Std + `invoiceId`, `clientId`, `status`, `method`, `from`, `to`, `minAmount`, `maxAmount`. `sortBy`: paymentDate, recordedAt, amount. `search`: reference.
- Resp: `200` `PagedList<PaymentDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E133 · `GET /api/v1/payments/{paymentId}`** — Get payment
- Roles/Scope as E131 · `Payments.Read` · SRS: SRS-FR-042
- Resp: `200` `PaymentDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E134 · `POST /api/v1/payments/{paymentId}/reverse`** — Reverse payment
- Roles: FIN (BRD) · Permission: `Payments.Reverse` · Scope: company-wide
- SRS: SRS-FR-045, SRS-PAY-003/004, SRS-AUTHZ-009, SRS-API-009, SRS-INT-001, BR-FR-037, SRS-AUD-002
- Headers: `Idempotency-Key` (**required**)
- Request: `{"reason":"Recorded against the wrong invoice","reversalDate":"2026-10-08","version":"..."}`
- Validation: **reason required**. The payment status is Recorded (an already-reversed payment returns 422). The original payment is never deleted.
- Resp: `200` `PaymentResultDto` (the original payment now `Reversed`, a compensating record linked through `reversalOfPaymentId`, and the invoice's updated balance/status). The accounting reversal is posted atomically. Audited.
- Errors: 400, 403, 404, 409, 422
- Idempotency: **Required** · Concurrency: **Required**

---

## 21. Expense APIs

`ExpenseDto`: `{id, amount, expenseDate, categoryId, description, status (Recorded, Approved, Rejected), recordedBy, contractId, assignmentId, departmentId, documentIds[], journalEntryId, rejectionReason, version}`. The approval requirement is **TBD** (OQ-02, SRS-TBD-15). The initial category list is **TBD** (SRS-EXP-002). The recognition point for accounting is **TBD** (SRS-EXP-004). Submission by Employees/Managers is **TBD** (BRD: Finance records).

### 21.1 Expense Categories

`ExpenseCategoryDto`: `{id, name, status}`. Categories are managed data (SRS-EXP-002).

**E135 · `GET /api/v1/expense-categories`**
- Roles: FIN (BRD), MGT (view) · Permission: `ExpenseCategories.Read` · Scope: company-wide
- SRS: SRS-FR-047, SRS-EXP-002
- Query: Std + `status`. `sortBy`: name.
- Resp: `200` `PagedList<ExpenseCategoryDto>` · Errors: 403
- Idempotency: N/A · Concurrency: N/A

**E136 · `POST /api/v1/expense-categories`**
- Roles: FIN · Permission: `ExpenseCategories.Manage` · SRS: SRS-FR-047, SRS-EXP-002
- Request: `{"name":"Travel"}` · Validation: unique, non-empty name.
- Resp: `201` `ExpenseCategoryDto` · Errors: 400, 403, 409
- Idempotency: Optional · Concurrency: N/A

**E137 · `PUT /api/v1/expense-categories/{id}`** — Rename
- Roles: FIN · Permission: `ExpenseCategories.Manage` · SRS: SRS-FR-047, SRS-EXP-006 (category change audited)
- Request: `{"name":"...","version":"..."}`
- Resp: `200` `ExpenseCategoryDto` · Errors: 400, 403, 404, 409
- Idempotency: N/A · Concurrency: Optional

**E138 · `POST /api/v1/expense-categories/{id}/activate`** and **E139 · `POST /api/v1/expense-categories/{id}/deactivate`** (**Recommendation**)
- Roles: FIN · Permission: `ExpenseCategories.Manage` · SRS: SRS-FR-047
- Validation: deactivation does not alter existing expenses. New expenses require an Active category.
- Resp: `200` `ExpenseCategoryDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 21.2 Expenses

**E140 · `GET /api/v1/expenses`**
- Roles: FIN (BRD), MGT (view, TBD) · Permission: `Expenses.Read` · Scope: company-wide
- SRS: SRS-FR-046, SRS-AUTHZ-005, SRS-EXP-005
- Query: Std + `categoryId`, `status`, `contractId`, `assignmentId`, `departmentId`, `from`, `to`, `minAmount`, `maxAmount`. `sortBy`: expenseDate, amount, createdAt. `search`: description.
- Resp: `200` `PagedList<ExpenseDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E141 · `POST /api/v1/expenses`** — Record expense
- Roles: FIN (BRD); others TBD · Permission: `Expenses.Create` · Scope: company-wide
- SRS: SRS-FR-046, 047, 048, 050, SRS-EXP-001/004/006, SRS-CQRS RecordExpense, EV-13
- Headers: `Idempotency-Key` (optional, Rec.)
- Request:
```json
{
  "amount": 1200.00,
  "expenseDate": "2026-10-05",
  "categoryId": "guid",
  "description": "Client site visit transport",
  "contractId": null,
  "assignmentId": "guid",
  "departmentId": null,
  "documentIds": ["guid"]
}
```
- Validation: `amount` > 0. The date is not in the future. The category is required and Active. Optional links to a contract/assignment/department must exist (SRS-FR-048). Linked documents exist and belong to the caller (via §17).
- Resp: `201` `ExpenseDto` (status Recorded). Raises `ExpenseRecorded`: the journal entry is created per policy (**TBD**), the anomaly check is queued (background, no impact on this response), and notifications go to Finance (**TBD**). Audited.
- Errors: 400, 403, 404, 422
- Idempotency: Optional · Concurrency: N/A

**E142 · `GET /api/v1/expenses/{id}`** — Roles/Scope as E140 · `Expenses.Read` · SRS: SRS-FR-046
- Resp: `200` `ExpenseDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E143 · `PUT /api/v1/expenses/{id}`** — Update expense
- Roles: FIN · Permission: `Expenses.Update` · Scope: company-wide
- SRS: SRS-FR-046/047/048, SRS-EXP-006
- Request: fields of E141 plus `"version":"..."`
- Validation: rules of E141. Edits after accounting recognition follow correction rules (**TBD**) and a recognized expense returns 409 until defined. Rejected expenses are read-only (Rec.).
- Resp: `200` `ExpenseDto`. Audited (old/new, including category changes).
- Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required** (Rec.)

**E144 · `POST /api/v1/expenses/{id}/approve`** and **E145 · `POST /api/v1/expenses/{id}/reject`** (**TBD workflow**)
- Roles: FIN, MGT (BRD "Finance/Mgmt") · Permission: `Expenses.Approve` · Scope: company-wide
- SRS: SRS-FR-049, SRS-EXP-003, BRP-10
- Request: approve `{"version":"..."}`. Reject `{"reason":"...","version":"..."}`.
- Validation: status is Recorded. A reason is required for reject (Rec.). Whether approval is required at all, and any threshold, is **TBD** (BRP-10).
- Resp: `200` `ExpenseDto`. Audited.
- Errors: 400, 403, 404, 409, 422 · Idempotency: N/A · Concurrency: **Required** (Rec.)

Supporting documents (SRS-FR-050): upload through `POST /documents` with `entityType=Expense` and list with `GET /documents?entityType=Expense&entityId=...` (§17).

---

## 22. Accounting APIs

Posted accounting data is the trusted source of financial truth (SRS-ACC-001). All ledger, balance, and trial-balance queries return **posted entries only** (SRS-FR-056/057/058). Fiscal period open/close is **TBD** (SRS-ACC-008, OQ-19), so no fiscal-period endpoints exist and no period-closed rule is enforced yet.

### 22.1 Chart of Accounts

`AccountDto`: `{id, code, name, type (Asset, Liability, Equity, Revenue, Expense), parentId, isActive, version}`. The seed chart is **TBD** (SRS-ACC-002).

**E146 · `GET /api/v1/chart-of-accounts`**
- Roles: FIN (BRD), MGT (view, BRD) · Permission: `Accounts.Read` · Scope: company-wide
- SRS: SRS-FR-051, SRS-ACC-002
- Query: Std + `type`, `isActive`, `parentId`. `sortBy`: code, name, type. `search`: code, name.
- Resp: `200` `PagedList<AccountDto>` · Errors: 403
- Idempotency: N/A · Concurrency: N/A

**E147 · `POST /api/v1/chart-of-accounts`**
- Roles: FIN · Permission: `Accounts.Manage` · SRS: SRS-FR-051, SRS-ACC-002
- Request: `{"code":"1100","name":"Accounts Receivable","type":"Asset","parentId":null}`
- Validation: unique code. The type is valid. The parent exists.
- Resp: `201` `AccountDto` · Errors: 400, 403, 404, 409
- Idempotency: Optional · Concurrency: N/A

**E148 · `GET /api/v1/chart-of-accounts/{id}`** — SRS-FR-051 · as E146 · Resp: `200` `AccountDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E149 · `PUT /api/v1/chart-of-accounts/{id}`**
- Roles: FIN · Permission: `Accounts.Manage` · SRS: SRS-FR-051, SRS-INT-006
- Request: `{"name":"...","parentId":"guid","version":"..."}`. `code` and `type` cannot change once the account has posted lines (Rec.).
- Resp: `200` `AccountDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required** (Rec.)

**E150 · `POST /api/v1/chart-of-accounts/{id}/activate`** and **E151 · `POST /api/v1/chart-of-accounts/{id}/deactivate`**
- Roles: FIN (BRD) · Permission: `Accounts.Manage` · SRS: SRS-FR-051
- Request: `{"version":"..."}`
- Validation: deactivation only if the account has no open use, such as Draft entries referencing it (SRS-FR-051). Otherwise `409` (`details[].code = ACCOUNT_IN_USE`).
- Resp: `200` `AccountDto` · Errors: 403, 404, 409
- Idempotency: N/A · Concurrency: **Required** (Rec.)

### 22.2 Journal Entries

**Statuses (SRS-ACC-003, proposed):** Draft, Posted, Reversed. Rules (SRS-JE-001..008, BRU-01): Σ debit = Σ credit, at least 2 lines, each line has exactly one of debit/credit > 0, and all accounts are active. **Draft** entries may be edited or deleted. **Posted** entries are immutable. The rule "posted entries are never edited or deleted, corrections via reversing entries" is **Proposed / TBD** (BRP-01, SRS-JE-003, SRS-TBD-09) and is applied in this API as such. Entry numbering is **TBD** (SRS-JE-008).

`JournalEntryDto`:
```json
{
  "id": "guid", "entryNumber": "TBD-scheme", "entryDate": "2026-10-07",
  "reference": "PMT-0001", "description": "Payment received",
  "status": "Draft", "sourceType": "Manual", "sourceId": null,
  "totalDebit": 5000.00, "totalCredit": 5000.00, "isBalanced": true, "difference": 0.00,
  "reversesEntryId": null, "reversedByEntryId": null,
  "lines": [
    { "id": "guid", "lineNumber": 1, "accountId": "guid", "accountCode": "1000", "debit": 5000.00, "credit": 0.00, "description": "Bank" },
    { "id": "guid", "lineNumber": 2, "accountId": "guid", "accountCode": "1100", "debit": 0.00, "credit": 5000.00, "description": "Receivable" }
  ],
  "createdBy": "guid", "postedAt": null, "version": "..."
}
```
`sourceType`/`sourceId` identify the originating transaction for generated entries (Invoice, Payment, Expense) or `Manual` (SRS-ACC-009, SRS-INT-005). Manual entries are allowed for Finance (**TBC**).

**E152 · `GET /api/v1/journal-entries`**
- Roles: FIN (BRD), MGT (view, BRD) · Permission: `JournalEntries.Read` · Scope: company-wide
- SRS: SRS-FR-052, SRS-ACC-003
- Query: Std + `status`, `from`, `to` (entry date), `sourceType`, `sourceId`, `accountId`, `createdBy`. `sortBy`: entryDate, entryNumber, createdAt, status. `search`: reference, description.
- Resp: `200` `PagedList<JournalEntrySummaryDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E153 · `POST /api/v1/journal-entries`** — Create draft entry
- Roles: FIN (BRD); System for generated entries (internal, not via this endpoint) · Permission: `JournalEntries.Create` · Scope: company-wide
- SRS: SRS-FR-052, SRS-JE-001/002, SRS-ACC-003/004, BR-FR-043
- Request:
```json
{
  "entryDate": "2026-10-07",
  "reference": "ADJ-001",
  "description": "Manual adjustment",
  "lines": [
    { "accountId": "guid", "debit": 500.00, "credit": 0.00, "description": "..." },
    { "accountId": "guid", "debit": 0.00, "credit": 500.00, "description": "..." }
  ]
}
```
- Validation: at least 2 lines. Each line has exactly one of debit/credit > 0. Amounts are positive decimals. Accounts exist and are Active. A Draft may be saved while unbalanced (Recommendation). The response reports `isBalanced` and `difference`, and the balance is enforced at posting. The posting date versus entry date and back-dating rules are **TBD** (SRS-JE-007). A client-supplied `status`, `entryNumber`, or `sourceType` is rejected (400).
- Resp: `201` `JournalEntryDto` (Draft). Audited.
- Errors: 400, 403, 404, 422 (inactive account, invalid line)
- Idempotency: Optional · Concurrency: N/A

**E154 · `GET /api/v1/journal-entries/{id}`** — SRS-FR-052 · as E152 · Resp: `200` `JournalEntryDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E155 · `PUT /api/v1/journal-entries/{id}`** — Update Draft header (and optionally replace lines)
- Roles: FIN · Permission: `JournalEntries.Update` · SRS: SRS-FR-052/055, SRS-JE-002
- Request: `{"entryDate":"...","reference":"...","description":"...","lines":[...],"version":"..."}` (`lines` is optional and replaces all lines when sent)
- Validation: Draft only. Editing a Posted or Reversed entry returns **409** (SRS-FR-055, Proposed). Line rules as E153.
- Resp: `200` `JournalEntryDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required** (Rec.)

**E156 · `DELETE /api/v1/journal-entries/{id}`** — Delete Draft
- Roles: FIN · Permission: `JournalEntries.Delete` · SRS: SRS-JE-002/003
- Validation: Draft only. Posted entries return 409 (corrections use reversal). System-generated Drafts attached to an open business transaction may not be deleted (Rec.).
- Resp: `204`. Audited.
- Errors: 403, 404, 409 · Idempotency: N/A · Concurrency: **Required** (Rec.)

**E157 · `POST /api/v1/journal-entries/{id}/validate`** — Check balance without posting (**Recommendation**)
- Roles: FIN · Permission: `JournalEntries.Read` · Scope: company-wide
- SRS: SRS-FR-053, SRS-JE-001/005, BRU-01
- Request: none
- Resp: `200` `JournalEntryValidationDto` `{isValid, isBalanced, difference, errors[]}`. This is read-only and changes no state.
- Errors: 403, 404 · Idempotency: Not applicable · Concurrency: N/A

**E158 · `POST /api/v1/journal-entries/{id}/post`** — Post journal entry
- Roles: FIN (BRD) · Permission: `JournalEntries.Post` · Scope: company-wide
- SRS: SRS-FR-054, SRS-JE-001/004/005/006, SRS-INT-001, SRS-AUTHZ-009, SRS-API-009, SRS-CQRS PostJournalEntry, BR-FR-045, EV-14, N-11
- Headers: `Idempotency-Key` (**required**)
- Request: `{"version":"..."}`
- Validation: status Draft. At least 2 lines. Σ debit = Σ credit (422, message states the difference, SRS-JE-005). All accounts Active. Open period if periods are used (**TBD**). An already-posted entry returns 422.
- Resp: `200` `JournalEntryDto` (status Posted, `postedAt`). Posting changes state, ledger availability, balance effect, and the audit record atomically. `JournalEntryPosted` and N-11 are raised after commit.
- Errors: 403, 404, 409, 422 (unbalanced, inactive account, already posted, closed period TBD)
- Idempotency: **Required** · Concurrency: **Required**

**E159 · `POST /api/v1/journal-entries/{id}/reverse`** — Reverse a Posted entry (**Proposed / TBD**, BRP-01, OQ-10)
- Roles: FIN · Permission: `JournalEntries.Reverse` · Scope: company-wide
- SRS: SRS-FR-055, SRS-JE-003, SRS-AUD-002, SRS-API-009, AC-16
- Headers: `Idempotency-Key` (required)
- Request: `{"reason":"Posted to the wrong account","reversalDate":"2026-10-08","version":"..."}`
- Validation: status Posted and not already reversed. **reason required** (Rec.). If confirmed, the reversal entry references the original, mirrors its lines with debit/credit swapped, and both remain visible. A reversal date inside a closed period is **TBD**.
- Resp: `201` `JournalEntryDto` (the reversing entry, linked via `reversesEntryId`). The original becomes `Reversed`.
- Errors: 400, 403, 404, 409, 422
- Idempotency: **Required** · Concurrency: **Required**
- Note: this endpoint's availability depends on confirmation of BRP-01 and the reversal policy (OQ-10).

**E160 · `GET /api/v1/journal-entries/{id}/lines`**
- Roles/Scope as E152 · Permission: `JournalEntries.Read` · SRS: SRS-ACC-004
- Resp: `200` `JournalLineDto[]` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E161 · `POST /api/v1/journal-entries/{id}/lines`** — Add line (Draft only)
- Roles: FIN · Permission: `JournalEntries.Update` · SRS: SRS-FR-052, SRS-ACC-004
- Request: `{"accountId":"guid","debit":0.00,"credit":100.00,"description":"...","version":"..."}`
- Validation: Draft only. Exactly one of debit/credit > 0. Account Active. Posted → 409.
- Resp: `201` `JournalEntryDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: Optional · Concurrency: **Required** (Rec.)

**E162 · `PUT /api/v1/journal-entries/{id}/lines/{lineId}`** — Update line (Draft only)
- Roles/Permission: as E161 · SRS: SRS-FR-052
- Request: as E161 · Resp: `200` `JournalEntryDto` · Errors: 400, 403, 404, 409, 422
- Idempotency: N/A · Concurrency: **Required** (Rec.)

**E163 · `DELETE /api/v1/journal-entries/{id}/lines/{lineId}`** — Remove line (Draft only)
- Roles/Permission: as E161 · SRS: SRS-FR-052, SRS-JE-002
- Validation: Draft only. Removing a line that leaves fewer than 2 lines is allowed on a Draft and flagged by `validate` and post.
- Resp: `200` `JournalEntryDto` · Errors: 403, 404, 409
- Idempotency: N/A · Concurrency: **Required** (Rec.)

**E164 · `GET /api/v1/journal-entries/{id}/source`** — Source transaction reference
- Roles: FIN, MGT (BRD "Finance/Mgmt") · Permission: `JournalEntries.Read` · Scope: company-wide
- SRS: SRS-FR-059, SRS-INT-005, BR-FR-050, BRU-06, AC-07
- Resp: `200` `SourceReferenceDto` `{sourceType (Invoice, Payment, Expense, Manual), sourceId, displayReference, link:{resource, id}}`
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

### 22.3 Ledger

**E165 · `GET /api/v1/ledger/accounts/{accountId}`** — General ledger movements of an account
- Roles: FIN (BRD), MGT (view, BRD) · Permission: `Ledger.Read` · Scope: company-wide
- SRS: SRS-FR-056, 059, SRS-ACC-005, BR-FR-047, BRU-06
- Path: `accountId` (Guid)
- Query: `from`, `to` (entry date, required period), `sourceType`, `page`, `pageSize`, `sortDirection` (default `asc` by date).
- Resp: `200` `LedgerDto`
```json
{
  "data": {
    "accountId": "guid", "accountCode": "1100", "accountName": "Accounts Receivable",
    "from": "2026-10-01", "to": "2026-10-31",
    "openingBalance": 0.00, "totalDebit": 8000.00, "totalCredit": 5000.00, "closingBalance": 3000.00,
    "lines": [
      { "journalEntryId": "guid", "entryNumber": "TBD", "entryDate": "2026-10-07", "debit": 8000.00, "credit": 0.00, "runningBalance": 8000.00, "description": "Invoice issued", "sourceType": "Invoice", "sourceId": "guid" }
    ]
  },
  "pagination": { "page": 1, "pageSize": 20, "totalCount": 2, "totalPages": 1 },
  "correlationId": "guid"
}
```
Only **Posted** lines are returned. Each line carries a source reference for drill-down (SRS-FR-059).
- Errors: 400 (invalid period), 403, 404 · Idempotency: N/A · Concurrency: N/A

### 22.4 Account Balances

**E166 · `GET /api/v1/account-balances`** — Balances of accounts as of a date
- Roles: FIN, MGT (view, BRD) · Permission: `Balances.Read` · Scope: company-wide
- SRS: SRS-FR-057, SRS-ACC-006, BR-FR-048
- Query: `asOfDate` (default: today, Rec.), `type`, `isActive`, `includeZeroBalances` (default false), `page`, `pageSize`. `sortBy`: code, balance.
- Resp: `200` `PagedList<AccountBalanceDto>` `{accountId, code, name, type, debitTotal, creditTotal, balance, balanceSide, asOfDate}`. Derived from posted lines. Materialized snapshots, if used, must reconcile (SRS-ACC-006).
- Errors: 400, 403 · Idempotency: N/A · Concurrency: N/A

**E167 · `GET /api/v1/account-balances/{accountId}`**
- Roles/Scope as E166 · Permission: `Balances.Read` · SRS: SRS-FR-057, SRS-CQRS GetAccountBalance
- Query: `asOfDate`
- Resp: `200` `AccountBalanceDto` · Errors: 400, 403, 404
- Idempotency: N/A · Concurrency: N/A

### 22.5 Trial Balance

**E168 · `GET /api/v1/trial-balance`**
- Roles: FIN (BRD), MGT (view, BRD) · Permission: `TrialBalance.Read` · Scope: company-wide
- SRS: SRS-FR-058, SRS-ACC-007, SRS-INT-004, BR-FR-049, AC-05
- Query: either `asOfDate`, or `from` and `to` (period). Also `type`, `includeZeroBalances`.
- Resp: `200` `TrialBalanceDto`
```json
{
  "data": {
    "asOfDate": "2026-10-31",
    "accounts": [ { "accountId": "guid", "code": "1000", "name": "Bank", "type": "Asset", "debitBalance": 5000.00, "creditBalance": 0.00 } ],
    "totalDebit": 5000.00, "totalCredit": 5000.00, "isBalanced": true, "integrityIncident": false
  },
  "message": null,
  "correlationId": "guid"
}
```
A mismatch is returned as `200` with `isBalanced=false` and `integrityIncident=true` (flagged as an integrity incident per SRS-ACC-007). It is not returned as an error. Only posted data is used.
- Errors: 400 (both or neither of asOfDate and period), 403
- Idempotency: N/A · Concurrency: N/A

### 22.6 Reconciliation

**E169 · `GET /api/v1/accounting/reconciliation`** — Reconcile invoice/payment balances against the receivable ledger (**Recommendation**)
- Roles: FIN · Permission: `Accounting.Reconcile` · Scope: company-wide
- SRS: SRS-INT-003, SRS-INT-004, SRS-ACC-001/010
- Query: `asOfDate`
- Resp: `200` `ReconciliationDto` `{asOfDate, invoiceOpenBalanceTotal, receivableLedgerBalance, difference, isReconciled}`. The mapping to the receivable account depends on the accounting policy, which is **TBD** (OQ-11). Until then, the endpoint is conditional.
- Errors: 400, 403, 422 (account mapping not configured)
- Idempotency: N/A · Concurrency: N/A

---

## 23. Reporting APIs

All reports are read-only and computed from posted accounting data (or reconciled invoice/payment data for AR). They must not use independent formulas that conflict with accounting (SRS §16, SRS-ACC-001, AC-06). Every report response carries the following metadata:

```json
{
  "report": "ProfitAndLoss", "parameters": { "from": "2026-01-01", "to": "2026-09-30" },
  "generatedAt": "2026-10-07T09:30:00Z", "dataSource": "PostedLedger"
}
```

**Mode.** `GET /reports/*` runs **synchronously**. Large reports run asynchronously through `POST /reports/generate` (E179), which returns `202` and a job (SRS §23, SRS-NFR-003). The threshold between the two is **TBD — Requires Performance/SLA Decision**. **Export:** formats (PDF/Excel/CSV) are **TBD** (SRS §16), so no export endpoint or `format` parameter is defined.

| Report | Endpoint | Filters | Roles | Scope | Data source | Mode | Pagination |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Revenue | E170 | from, to, clientId, serviceId, contractId, groupBy | MGT, FIN (BRD) | Company-wide | Ledger (revenue accounts) | Sync / async via E179 | Breakdown optional |
| Expenses | E171 | from, to, categoryId, contractId, assignmentId, departmentId, groupBy | MGT, FIN | Company-wide | Ledger (expense accounts) | Sync / async | Breakdown optional |
| Profit & Loss | E172 | from, to | MGT, FIN | Company-wide | Ledger | Sync / async | No |
| Accounts Receivable | E173 | asOfDate, clientId | FIN, MGT | Company-wide | Invoices/payments reconciled to receivable account | Sync / async | Yes (invoice rows) |
| Accounts Payable | E174 | **TBD** | FIN | Company-wide | **TBD** (OQ-15) | **TBD** | **TBD** |
| Cash Flow | E175 | from, to | MGT, FIN | Company-wide | Ledger (cash accounts); method TBD | Sync / async | No |
| Trial Balance | E176 | asOfDate or from/to | FIN | Company-wide | Ledger | Sync | Optional |
| Financial KPIs | E177 | from, to | MGT (BRD) | Company-wide | Reports above | Sync | No |
| Operational KPIs | E178 | from, to, managerId, employeeId | MGT, MGR (scope) | MGT company-wide, MGR manager/team | Operational data | Sync | No |

Common: `Idempotency: N/A` (read-only) · `Concurrency: N/A`. Common errors: 400 (invalid period/params), 403.

**E170 · `GET /api/v1/reports/revenue`** — Permission: `Reports.Revenue.Read` · SRS: SRS-FR-060, BR-FR-051, SRS-CQRS GetRevenue
- Query: `from`, `to` (required), `clientId`, `serviceId`, `contractId`, `groupBy` (Client, Service, Contract, Month; Rec.)
- Resp: `200` `RevenueReportDto` `{from, to, totalRevenue, breakdown:[{key, label, amount}], meta}`
- Errors: 400, 403

**E171 · `GET /api/v1/reports/expenses`** — Permission: `Reports.Expenses.Read` · SRS: SRS-FR-061, BR-FR-052
- Query: `from`, `to`, `categoryId`, `contractId`, `assignmentId`, `departmentId`, `groupBy` (Category, Context, Month)
- Resp: `200` `ExpenseReportDto` `{totalExpenses, breakdown, meta}` · Errors: 400, 403

**E172 · `GET /api/v1/reports/profit-and-loss`** — Permission: `Reports.ProfitAndLoss.Read` · SRS: SRS-FR-062, BR-FR-053, SRS-CQRS GetProfit
- Query: `from`, `to` (required)
- Resp: `200` `ProfitAndLossDto` `{revenueTotal, expenseTotal, netProfit, revenueLines[], expenseLines[], meta}` · Errors: 400, 403

**E173 · `GET /api/v1/reports/accounts-receivable`** — Permission: `Reports.AccountsReceivable.Read` · SRS: SRS-FR-063, BR-FR-054
- Query: `asOfDate`, `clientId`, `page`, `pageSize`, `sortBy` (dueDate, remainingBalance, daysOverdue)
- Resp: `200` `AccountsReceivableDto` `{asOfDate, totalOutstanding, totalOverdue, agingBuckets:[{bucket, amount}], invoices:[...]}`. Aging bucket boundaries are **TBD** (SRS §16). The totals must reconcile with the receivable ledger (SRS-FR-063).
- Errors: 400, 403

**E174 · `GET /api/v1/reports/accounts-payable`** — **TBD — Requires Architectural/Product Decision** (OQ-15, SRS-FR-064, Should)
- Roles: FIN · Permission: `Reports.AccountsPayable.Read`
- SRS: SRS-FR-064, BR-FR-055
- The data model for supplier bills is not defined. Request parameters and response schema are **TBD**. The endpoint is reserved and is counted in the inventory as a conditional endpoint. No behaviour is confirmed.
- Errors: 403

**E175 · `GET /api/v1/reports/cash-flow`** — Permission: `Reports.CashFlow.Read` · SRS: SRS-FR-065, BR-FR-056
- Query: `from`, `to`, `groupBy` (Month, Week)
- Resp: `200` `CashFlowReportDto` `{inflow, outflow, net, series:[{period, inflow, outflow, net}], meta}`. The direct/indirect method is **TBD** and not selectable.
- Errors: 400, 403

**E176 · `GET /api/v1/reports/trial-balance`** — Permission: `Reports.TrialBalance.Read` · SRS: SRS-FR-066, BR-FR-057
- Query: as E168 (`asOfDate` or `from`/`to`, `type`, `includeZeroBalances`)
- Resp: `200` `TrialBalanceDto` (identical figures to E168) · Errors: 400, 403

**E177 · `GET /api/v1/reports/financial-kpis`** — Permission: `Reports.FinancialKpis.Read` · SRS: SRS-FR-067, BR-FR-058
- Query: `from`, `to`
- Resp: `200` `FinancialKpisDto` `{totalRevenue, totalExpenses, netProfit, outstandingReceivables, overdueAmount, collectionRate, cashPosition, meta}`. The formulas for rates (for example `collectionRate`) are backend-defined and **TBD**. All values must agree with the reports above and the dashboards (AC-17).
- Errors: 400, 403

**E178 · `GET /api/v1/reports/operational-kpis`** — Permission: `Reports.OperationalKpis.Read` · SRS: SRS-FR-068, BR-FR-059
- Query: `from`, `to`, `managerId`, `employeeId`. A MGR is restricted to own assignments/team (the scope rule is **TBD**).
- Resp: `200` `OperationalKpisDto` `{activeAssignments, taskCompletionRate, onTimeDeliveryRate, overdueTasks, workload:[{employeeId, openTasks}], meta}`
- Errors: 400, 403

> The BRD's Sales/CRM KPIs are Could Have and are not in the SRS. No endpoint is defined.

**E179 · `POST /api/v1/reports/generate`** — Generate a large report asynchronously
- Roles: as the underlying report · Permission: `Reports.Generate` plus the report's own permission · Scope: as the report
- SRS: SRS §16 ("Large reports may run asynchronously"), SRS-FR-083, SRS §23, SRS-BG-001..006, WF-09, N-17
- Request: `{"reportType":"ProfitAndLoss","parameters":{"from":"2026-01-01","to":"2026-09-30"}}`. `reportType` values: Revenue, Expenses, ProfitAndLoss, AccountsReceivable, CashFlow, TrialBalance. AccountsPayable is TBD.
- Validation: the same parameter validation as the synchronous endpoint. The authorization context of the requester is captured at submission and enforced at execution (SRS-BG-002).
- Resp: `202 Accepted` `JobAcceptedDto` `{jobId, type:"ReportGeneration", status:"Queued", statusUrl:"/api/v1/jobs/{jobId}"}` with a `Location` header. The result is fetched with E193. N-17 is sent on completion or failure.
- Errors: 400, 403, 503
- Idempotency: Optional · Concurrency: N/A

---

## 24. Dashboard APIs

Dashboards are read-only and use **the same trusted sources and calculations as reports** (SRS §17, AC-17). Each response includes `dataAsOf`. Caching/staleness rules are **TBD** (SRS §17) and must never contradict reports. A missing or unavailable value is returned as `null` with an `unavailable` marker and is never fabricated (WF-10). Live refresh (Could, SRS-FR-084) uses the SignalR hub (§26), and no polling endpoint is defined. Idempotency: N/A and Concurrency: N/A for all four. Common errors: 400, 403.

**E180 · `GET /api/v1/dashboards/management`** — CEO / Management dashboard
- Roles: MGT (BRD) · Permission: `Dashboards.Management.Read` · Scope: company-wide
- SRS: SRS-FR-069, §17, BR-FR-060
- Query: `from`, `to` (default period TBD)
- Resp: `200` `ManagementDashboardDto`
```json
{
  "data": {
    "period": { "from": "2026-01-01", "to": "2026-09-30" },
    "revenue": 0.00, "expenses": 0.00, "netProfit": 0.00,
    "trend": [ { "period": "2026-09", "revenue": 0.00, "expenses": 0.00, "profit": 0.00 } ],
    "outstandingReceivables": 0.00, "overdueAmount": 0.00, "cashPosition": 0.00,
    "operationalKpis": { "activeAssignments": 0, "taskCompletionRate": 0.0, "onTimeDeliveryRate": 0.0, "overdueTasks": 0 },
    "latestAiInsights": [],
    "dataAsOf": "2026-10-07T09:30:00Z"
  },
  "message": null,
  "correlationId": "guid"
}
```
`latestAiInsights` returns summaries of recent AI results the caller may read. It depends on whether AI results are persisted (**TBD**, SRS-AI-010) and is empty otherwise.

**E181 · `GET /api/v1/dashboards/finance`** — Finance dashboard
- Roles: FIN (BRD) · Permission: `Dashboards.Finance.Read` · Scope: company-wide
- SRS: SRS-FR-069, §17
- Query: `from`, `to`
- Resp: `200` `FinanceDashboardDto` `{invoicesByStatus:{Draft,Issued,PartiallyPaid,Paid,Overdue,Cancelled}, overdueInvoices:[...], recentPayments:[...], outstandingBalances, expensesSummary, trialBalanceStatus:{isBalanced, asOfDate}, flaggedAnomalies:[...], dataAsOf}`. Flagged anomalies depend on persistence of AI results (**TBD**).

**E182 · `GET /api/v1/dashboards/manager`** — Manager dashboard
- Roles: MGR (BRD) · Permission: `Dashboards.Manager.Read` · Scope: manager/team (own assignments and team)
- SRS: SRS-FR-069, §17
- Resp: `200` `ManagerDashboardDto` `{assignments:[{id, title, status, progress}], teamTasksByStatus, upcomingDeadlines:[...], workloadPerEmployee:[...], dataAsOf}`

**E183 · `GET /api/v1/dashboards/employee`** — Employee dashboard
- Roles: EMP (BRD); any role may view its own (Rec.) · Permission: `Dashboards.Employee.Read` · Scope: self (own data only)
- SRS: SRS-FR-069, §17
- Resp: `200` `EmployeeDashboardDto` `{myTasks:[...], taskCountsByStatus, deadlines:[...], recentNotifications:[...], dataAsOf}`

---

## 25. Notification APIs

Persisted notifications are returned to their recipient only (SRS-FR-078, SRS-RT-003/004, BR-FR-069). Notifications are created internally by business events and are never created by clients. Persisted types are N-01..N-15, N-17, N-18 (SRS-RT-010). Preferences are **TBD** (OQ-04, SRS-FR-079, Could Have), so no preference endpoints are defined.

`NotificationDto`: `{id, type, priority (Low, Medium, High), title, message, relatedEntityType, relatedEntityId, actionRef, createdAt, isRead, readAt}`. The payload contains only data the recipient may see (SRS-RT-004).

Common: Roles: any authenticated user · Scope: **recipient-specific (self)** · Idempotency: N/A · Concurrency: N/A.

**E184 · `GET /api/v1/notifications`** — Notification history and missed notifications
- Permission: none beyond authentication (recipient-scoped) · SRS: SRS-FR-078, SRS-RT-008/009, BR-FR-069
- Query: Std + `isRead`, `type`, `priority`, `createdFrom`, `createdTo`. `createdFrom` is also used on reconnect to fetch missed items (§26). `sortBy`: createdAt (default desc), priority.
- Resp: `200` `PagedList<NotificationDto>` · Errors: 400

**E185 · `GET /api/v1/notifications/{id}`** — SRS-FR-078
- Resp: `200` `NotificationDto` · Errors: 404 (also when it belongs to another user, so existence is not leaked)

**E186 · `POST /api/v1/notifications/{id}/read`** — Mark read
- SRS: SRS-FR-078
- Request: none · Resp: `200` `NotificationDto` (naturally idempotent) · Errors: 404

**E187 · `POST /api/v1/notifications/read-all`** — Mark all as read
- SRS: SRS-FR-078
- Request: `{"before":"2026-10-07T09:30:00Z"}` (optional)
- Resp: `200` `{updatedCount}` · Errors: 400

**E188 · `GET /api/v1/notifications/unread-count`** (**Recommendation**)
- SRS: SRS-FR-078, SRS-RT-008
- Resp: `200` `{unreadCount}`

> There is no endpoint to create or delete notifications. Delete/archive is not defined by the SRS (**TBD**).

---

## 26. SignalR / Real-Time API

This section describes a **SignalR hub**, not REST endpoints. It is separate from the HTTP endpoint inventory. SRS-API-012 requires one authenticated connection endpoint for notifications.

| Item | Value |
| --- | --- |
| Hub path | `/hubs/notifications` (**Recommendation**; the SRS requires "one authenticated connection endpoint") |
| Transport | WebSockets, with the standard SignalR fallbacks (implementation detail) |
| Scope | The notification catalog N-01..N-18 (SRS-RT-001). Task/status updates (Should, SRS-RT-013) and dashboard refresh signals (Could) use the same hub and the same authorization. |
| Not in scope | Internal chat (Won't Have, SRS-RT-014). |

**Authentication (SRS-RT-002, SRS-AUTH-011)**
- The client connects with the same JWT access token. Browser WebSocket clients cannot send an `Authorization` header, so the token is supplied via the `access_token` query string on the hub connect/negotiate request (**Recommendation**). Servers must not log it. Otherwise the standard header is used.
- Unauthenticated or invalid-token connections are rejected (`401` at negotiate).
- Inactive or Locked users are rejected.

**User mapping and groups (SRS-RT-003)**
- A connection is bound to the authenticated user id. Delivery is per-user.
- Optional per-role groups (for example `role:Finance`) are possible. **Group membership is derived server-side from the user's roles and is never chosen by the client.** The clients expose no join/leave methods.
- Event → recipient mapping follows SRS-RT-005 (for example N-02 → task assignee, N-09/N-10 → Finance, N-12 → Sales/Management/Finance, N-15 → affected user and Admin). Recipients not specified in the SRS are **TBD**.

**Server → client messages** (Recommendation)

| Method | Payload | Purpose |
| --- | --- | --- |
| `ReceiveNotification` | `NotificationPayload` | A new notification (N-01..N-18). |
| `TaskStatusUpdated` | `{taskId, assignmentId, status, occurredAt}` | Real-time task update (Should, SRS-RT-013). |
| `DashboardRefreshRequested` | `{dashboard, occurredAt}` | Transient signal to re-fetch a dashboard (Could, SRS-FR-084). |

```json
{
  "notificationId": "guid",
  "type": "TaskAssigned",
  "priority": "High",
  "title": "New task assigned",
  "message": "Reconcile bank statements (due 2027-02-15)",
  "relatedEntityType": "Task",
  "relatedEntityId": "guid",
  "actionRef": { "resource": "tasks", "id": "guid" },
  "createdAt": "2026-10-07T09:31:00Z"
}
```

Payload fields follow SRS-RT-004. The payload includes only what the recipient is authorized to see. Amounts are included only for roles allowed to see financial data.

**Client → server methods.** None required. Marking notifications read uses REST (E186/E187). This keeps authorization and audit in one place (Recommendation).

**Notification type codes** (Recommendation; the persisted flag follows SRS-RT-010)

| N-ID | `type` | N-ID | `type` |
| --- | --- | --- | --- |
| N-01 | AssignmentGivenToManager | N-10 | InvoiceOverdue |
| N-02 | TaskAssigned | N-11 | FinancialOperationCompleted |
| N-03 | TaskStatusChanged | N-12 | ContractStatusChanged |
| N-04 | TaskDeadlineApproaching | N-13 | AssignmentStatusChanged |
| N-05 | TaskOverdue | N-14 | ApprovalRequestedOrDecided (workflow **TBD**) |
| N-06 | TaskCompleted | N-15 | PermissionChanged |
| N-07 | InvoiceCreated | N-16 | SystemAlert (persistence **TBD**; not listed in SRS-RT-010) |
| N-08 | InvoiceStatusChanged | N-17 | BackgroundJobCompletedOrFailed |
| N-09 | PaymentReceived | N-18 | AnomalyFlagged |

**Delivery behaviour (SRS-RT-006/007)**
- The notification is persisted first, and pushed only after the business transaction commits. Nothing is sent for rolled-back operations.
- Delivery failure never fails or rolls back the business operation (AC-18). Failures are logged. The persisted notification remains retrievable through E184.
- The guarantee level is a **Recommendation**: at-most-once push plus guaranteed retrieval via persistence.

**Reconnect and missed notifications (SRS-RT-008/009/012)**
- Clients reconnect automatically with a valid access token. They refresh the token via `POST /auth/refresh` first if it has expired.
- On every (re)connect, the client calls `GET /notifications?isRead=false` and/or `createdFrom=<last seen>` to recover missed items. It de-duplicates by `notificationId`.
- Offline users receive persisted notifications when next online. There is no email/SMS channel in this release (SRS-RT-009).

**Token expiry (SRS-RT-012, SRS-AUTH-011).** A long-lived connection is closed by the server when its access token expires (Recommendation). The client reconnects with a fresh token. The behaviour on the exact expiry moment is **TBD**.

**Failure behaviour.** A rejected connection returns `401`/`403`. Hub-internal errors are not exposed to clients. Real-time failures degrade to polling E184/E188.

**Scale-out.** A multi-instance deployment needs a shared backplane: **TBD — Requires Architectural Decision** (SRS-RT-011, SRS-TBD-13).

---

## 27. Audit APIs

Audit records are **append-only from the application perspective** (SRS-AUD-005). There are no create, update, or delete endpoints. Audit writes happen internally in the same transaction as the audited operation (SRS-AUD-004). Sensitive values (passwords, tokens) are never stored (SRS-AUD-007). Retention is **TBD** (SRS-AUD-009). The audit framework is **TBD** (SRS-AUD-008). **Reviewer roles are TBD — Requires Architectural/Product Decision** (OQ-17, SRS-AUD-006): Admin, Finance, and Management are candidates only.

`AuditLogDto`: `{id, occurredAt, userId, action, entityType, entityId, outcome, oldValues, newValues, correlationId, financialReference:{type, id}}`. Passwords, tokens, and secrets are never present.

**E189 · `GET /api/v1/audit-logs`** — Search audit records
- Roles: ADM, FIN, MGT (all **TBD**) · Permission: `Audit.Read` · Scope: TBD (a reviewer may be limited to relevant areas, for example FIN to financial records)
- SRS: SRS-FR-082, SRS-AUD-001/003/006, BR-FR-073
- Query: Std + `userId`, `entityType`, `entityId`, `action`, `outcome`, `from`, `to`, `financialReferenceType`, `financialReferenceId`, `correlationId`. `sortBy`: occurredAt (default desc), action, entityType. `search`: not supported on `oldValues`/`newValues`.
- Resp: `200` `PagedList<AuditLogDto>`
- Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A
- Note: the audit review of sensitive data is itself audited (**TBD** scope, SRS-AUD-002).

**E190 · `GET /api/v1/audit-logs/{id}`** — Audit record detail
- Roles/Scope as E189 · Permission: `Audit.Read` · SRS: SRS-FR-082, SRS-AUD-003
- Resp: `200` `AuditLogDto` (full old/new values) · Errors: 403, 404
- Idempotency: N/A · Concurrency: N/A

---

## 28. Background Job APIs

Jobs cover AI analysis, large report generation, cash-flow forecasting, anomaly detection, and large financial calculations (SRS §23, SRS-FR-083). System-internal jobs (overdue detection, notification processing) are not exposed. Financial postings are never background jobs and remain synchronous and atomic (SRS-BG-004). The background library and hosting are **TBD** (SRS-BG-007). The retry counts and backoff are **TBD** (SRS-BG-003).

`JobDto`: `{id, type, status, requestedBy, parametersSummary, createdAt, startedAt, completedAt, resultAvailable, errorSummary, correlationId}`.
- **Job states:** Queued → Running → Succeeded / Failed / Cancelled (SRS §23).
- **Job types:** AiFinancialAnalysis, AiAnomalyDetection, AiCashFlowForecast, AiReportSummary, ReportGeneration, LargeFinancialCalculation.
- **Scope:** the requester sees their own jobs. The visibility of others' jobs (Admin) is **TBD**.
- **Result retention:** **TBD** (SRS-BG-005).
- **Authorization:** the context of the requesting user is captured at submission and enforced at execution (SRS-BG-002).
- **Idempotency of execution:** guarded against duplicate financial effects (SRS-BG-004). This is internal.

**E191 · `GET /api/v1/jobs`**
- Roles: any authenticated user (own jobs) · Permission: `Jobs.Read` · Scope: self
- SRS: SRS-BG-001/006
- Query: Std + `type`, `status`, `createdFrom`, `createdTo`. `sortBy`: createdAt (default desc), status.
- Resp: `200` `PagedList<JobDto>` · Errors: 400, 403
- Idempotency: N/A · Concurrency: N/A

**E192 · `GET /api/v1/jobs/{id}`** — Poll job status
- Roles/Scope as E191 · Permission: `Jobs.Read` · SRS: SRS-BG-001/006, AC-15
- Resp: `200` `JobDto`. Clients poll this and also receive N-17. `Retry-After` is a Recommendation.
- Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E193 · `GET /api/v1/jobs/{id}/result`** — Retrieve the job result
- Roles/Scope as E191 · Permission: `Jobs.Read` · SRS: SRS-BG-005, SRS-AI-003
- Resp: `200` a type-specific result DTO (for example `ReportResultDto`, or the AI result DTO of §29). The shape depends on `job.type`.
- Errors: 403, 404, 409 (`details[].code = JOB_NOT_COMPLETED`, or the job Failed/Cancelled; the reason is in `errorSummary`), 422 (the result retention has expired, TBD)
- Idempotency: N/A · Concurrency: N/A

**E194 · `POST /api/v1/jobs/{id}/cancel`** — Cancel a job (**Recommendation; cancellation semantics TBD**)
- Roles: the requester · Permission: `Jobs.Cancel` · Scope: self
- SRS: SRS §23 (state "Cancelled" is listed; no cancellation operation or mechanism is defined). SRS-BG-007 is TBD.
- Request: none
- Validation: the job is Queued or Running. A job already finished returns 422. Whether a Running job can be interrupted depends on the chosen background framework (**TBD**).
- Resp: `202` `JobDto` (cancellation requested) or `200` if already cancelled. Audited where applicable.
- Errors: 403, 404, 422
- Idempotency: N/A (naturally idempotent) · Concurrency: N/A

---

## 29. AI APIs

**AI is read-only and advisory (SRS-AI-009, BRU principle).** No AI endpoint creates, updates, or deletes invoices, payments, expenses, journal entries, clients, tasks, contracts, or any other business or financial state. The Gemini model has no tools or capabilities to read additional data or change state (SRS-AI-007). The selected provider/model is Google Gemini `gemini-3.8-flash`. Its API key is supplied through the `Gemini:ApiKey` configuration key (for example, the `Gemini__ApiKey` environment variable); it must not be committed to source or settings files.

**Processing flow (SRS §22.1):** authentication → authorization (permission to use AI and the analysis type) → determine the requester's data scope → retrieve trusted data → backend KPI/financial calculations → build structured AI context → AI model → response validation → response with facts separated from commentary.

**Common behaviour**
- **Provider configuration:** The implementation calls Google's Gemini Developer API `generateContent` endpoint using `gemini-3.8-flash`. Configure `Gemini__ApiKey` in the process environment or use an equivalent secret provider. If no key is configured, submission returns `503 AI_PROVIDER_UNAVAILABLE`. No OpenAI provider is included.
- **Asynchronous.** All four capabilities run as background jobs (SRS §23, BRD §21 background operations). Submission returns `202 Accepted` with `JobAcceptedDto` `{jobId, type, status:"Queued", statusUrl}` and a `Location` header. A short synchronous wait for report summarization is **TBD**.
- **Authorization.** Runs under the requesting user's authorization. The context contains only data that user may read (SRS-AI-002, SRS-AUTHZ-006). Roles: MGT and FIN (BRD); MGR is TBD. A request touching out-of-scope data fails with `403`, and the response never reveals the existence or values of restricted data (SRS-AI-005).
- **Numeric integrity.** All financial figures come from backend calculations over trusted data. The model never computes or invents authoritative figures (SRS-AI-001, SRS-FR-076). Every number in the output must exist in the supplied context, or be a clearly marked estimate or forecast (SRS-AI-004). Free-text numbers not in context are stripped or flagged. Whether a failed validation **rejects** the result or **flags** it is **TBD** (SRS-AI-004). The result's `validation` block states the outcome.
- **Result shape.** All AI results separate **Calculated Facts** from **AI Commentary** (SRS-AI-003, BRU-10).

```json
{
  "jobId": "guid",
  "type": "AiFinancialAnalysis",
  "calculatedFacts": [
    { "label": "Net profit", "value": 125000.00, "period": { "from": "2026-01-01", "to": "2026-09-30" }, "source": { "type": "ProfitAndLossReport", "reference": "..." } }
  ],
  "aiCommentary": { "summary": "...", "recommendations": ["..."] },
  "limitations": ["..."],
  "validation": { "status": "Passed", "flaggedItems": [] },
  "generatedAt": "2026-10-07T09:40:00Z"
}
```

- **Prompt-injection handling.** Free-text request fields (`question`) and data fields are treated as untrusted and delimited from instructions (SRS-AI-007). Outputs are sanitized before return.
- **Failure behaviour (SRS-AI-006).** A provider timeout or error after enqueueing marks the job `Failed` with `AI_PROVIDER_UNAVAILABLE` or `AI_PROVIDER_INVALID_RESPONSE`; there is no partial result. A missing API key is returned synchronously as `503 AI_PROVIDER_UNAVAILABLE`. N-17 notifications are not yet connected to the worker. Provider error details use the standard error contract when the envelope is implemented.
- **Audit (SRS-AI-010, SRS-AUD-002).** Every request is recorded in `AIRequests` (user, type, provider/model, status, time, and failure summary); generated results are persisted in the associated background-job record. The result retention follows the job retention (**TBD**).
- **Data minimization (SRS-AI-008).** Minimum necessary data is sent to the provider. The pseudonymization policy is **TBD** (OQ-07).

Common for E195–E198: Idempotency: Optional (Recommendation, avoids duplicate jobs) · Concurrency: N/A. Request-shape and model-validation errors return `400`; once accepted, source-data or provider errors are reported in the job status/result rather than as a synchronous `422`.

**E195 · `POST /api/v1/ai/financial-analysis`** — Request financial analysis
- Roles: MGT, FIN (BRD) · Permission: `Ai.FinancialAnalysis.Request` · Scope: the requester's authorized data
- SRS: SRS-FR-071, 075, 076, SRS-AI-001..010, SRS-AUTHZ-006/009, BR-FR-062, WF-11
- Request:
```json
{
  "analysisType": "TrendsAndRisks",
  "question": "Why did profit decline in Q3?",
  "period": { "from": "2026-07-01", "to": "2026-09-30" }
}
```
`analysisType` values are **TBD** (the catalog is not defined). `question` is optional untrusted free text.
- Validation: the permission for AI use and for the analysis type. The period is valid. Sufficient data exists (else the job reports a stated limitation).
- Resp: `202` `JobAcceptedDto`. The result (via E201/E193) is the structure shown above.
- Errors: 400 (invalid request shape), 403, 503 (Gemini key is not configured). Invalid periods or unavailable source data fail the accepted background job with an error summary.

**E196 · `POST /api/v1/ai/anomaly-detection`** — Request expense anomaly detection
- Roles: FIN, MGT (BRD) · Permission: `Ai.AnomalyDetection.Request` · Scope: expense data the requester may read
- SRS: SRS-FR-072, SRS-EXP-005, BR-FR-063, N-18
- Request: `{"from":"2026-01-01","to":"2026-09-30","categoryId":null,"contractId":null}`
- Resp: `202` `JobAcceptedDto`. The result contains currency-grouped expense count/amount facts, `aiCommentary`, `flags: [{expenseId, reason, confidence}]`, limitations, and validation. Flags are advisory and require human review. The current detector compares the 200 highest-value matching approved/paid expenses; other detection approaches remain **TBD** (OQ-08). N-18 notification delivery is not yet connected.
- Errors: 400 (invalid request shape), 403, 503 (Gemini key is not configured). Invalid periods or unavailable source data fail the accepted background job with an error summary.

> **TBD:** a reviewable "dismiss as false positive" action (SRS-FR-072: "false positives reviewable") needs a stored anomaly record, whose persistence is TBD (SRS-AI-010). No endpoint is defined. Any such action must never modify the underlying expense.

**E197 · `POST /api/v1/ai/cash-flow-forecast`** — Request cash-flow forecast
- Roles: MGT, FIN (BRD) · Permission: `Ai.CashFlowForecast.Request` · Scope: authorized aggregates
- SRS: SRS-FR-073, BR-FR-064, OQ-09
- Request: `{"horizonDays":60}`. The allowed horizon values are **TBD** (OQ-09, Recommendation: 30/60/90 days). A schedule trigger is TBD.
- Resp: `202` `JobAcceptedDto`. The result contains backend-calculated historical facts, `series:[{date, inflow, outflow, net, cumulativeNet}]`, `assumptions[]`, `aiCommentary`, and `isEstimate: true`. The forecast uses trailing 365-day averages; Gemini only explains the estimate. Numeric claims in AI commentary are removed and reported in `validation.flaggedItems` (SRS §22.3).
- Errors: 400 (invalid horizon), 403, 503 (Gemini key is not configured). Unavailable source data fails the accepted background job with an error summary.

**E198 · `POST /api/v1/ai/report-summary`** — Request report summary
- Roles: MGT (BRD); FIN (TBD) · Permission: `Ai.ReportSummary.Request` · Scope: requires access to the underlying report
- SRS: SRS-FR-074, BR-FR-065
- Request: `{"reportType":"ProfitAndLoss","parameters":{"from":"2026-01-01","to":"2026-09-30"}}`, or `{"reportJobId":"guid"}` to summarize a previously generated report.
- Validation: the requester has permission for the underlying report (otherwise 403).
- Resp: `202` `JobAcceptedDto`. The result contains the report as `calculatedFacts` and advisory `aiCommentary`; numeric claims in AI commentary are removed and reported in `validation.flaggedItems` (SRS §22.3).
- Errors: 400 (invalid request shape), 403, 404 (`reportJobId` is not an owned completed report), 503 (Gemini key is not configured). Invalid report parameters fail the accepted background job with an error summary.

**E199 · `GET /api/v1/ai/jobs`** — List the caller's AI requests
- Roles: MGT, FIN · Permission: `Ai.Read` · Scope: self
- SRS: SRS-BG-006, SRS-AI-010
- Query: Std + `type` (AiFinancialAnalysis, AiAnomalyDetection, AiCashFlowForecast, AiReportSummary), `status`, `createdFrom`, `createdTo`. `sortBy`: `createdAt` or `status`; `descending`, `pageNumber`, `pageSize` (max 100).
- Resp: `200` `PagedList<JobDto>` (AI types only; a typed view over the same job store as §28)
- Errors: 400, 403 · Idempotency: N/A · Concurrency: N/A

**E200 · `GET /api/v1/ai/jobs/{id}`** — AI job status
- Roles/Scope as E199 · Permission: `Ai.Read` · SRS: SRS-BG-006, AC-15
- Resp: `200` `JobDto` · Errors: 403, 404 · Idempotency: N/A · Concurrency: N/A

**E201 · `GET /api/v1/ai/jobs/{id}/result`** — AI result retrieval
- Roles/Scope as E199 · Permission: `Ai.Read` · SRS: SRS-AI-003/004, SRS-BG-005
- Resp: `200` `AiResultDto` (facts, commentary, limitations, validation, and the capability-specific block). Only the requester can retrieve it.
- Errors: 403, 404, 409 (`JOB_NOT_COMPLETED`, or the job Failed/Cancelled), 422 (result expired, retention TBD)
- Idempotency: N/A · Concurrency: N/A

---

## 30. Health & System APIs

These are **Technical / Infrastructure Endpoints**, not business APIs. They do not use `/api/v1` or the business response envelope. The authentication behavior below records the current implementation; the difference from the general SRS bearer-token rule (SRS-API-006) remains an architectural decision.

**E202 · `GET /health`** — Aggregate health (**Technical / Infrastructure Endpoint**)
- Auth: `System.Health.Read` authorization policy (implemented)
- SRS: SRS-NFR-011
- Resp: `200` `{status:"Healthy" or "Degraded" or "Unhealthy", checks:[{name, status}]}`. `503` when Unhealthy. Currently the registered aggregate check is the database. No secrets or sensitive data are returned.

**E203 · `GET /health/live`** — Liveness (**Technical / Infrastructure Endpoint**)
- Auth: anonymous (implemented) · SRS: SRS-NFR-011
- Resp: `200` with plain-text `Ok` when the process is running.

**E204 · `GET /health/ready`** — Readiness (**Technical / Infrastructure Endpoint**)
- Auth: anonymous (implemented) · SRS: SRS-NFR-011
- Resp: uses the ASP.NET Core health-check response; database is the currently tagged readiness dependency, returning `503` when unhealthy.

**E205 · `GET /openapi/v1.json`** — Machine-readable API description (**Technical / Infrastructure Endpoint**, Recommendation)
- Auth: Development environment only (implemented) · SRS: SRS-API-013
- Resp: `200` OpenAPI document for `v1`, served by Swagger at this path in Development.

Idempotency: N/A · Concurrency: N/A for all four.

---

## 31. Security Requirements

| Topic | Specification | Basis |
| --- | --- | --- |
| Transport | HTTPS only. Secrets are not in source. | SRS-NFR-001 |
| JWT bearer | `Authorization: Bearer` on every endpoint except login and refresh. Short-lived access token. Claims carry identity and roles. | SRS-AUTH-002/010, SRS-API-006 |
| Refresh tokens | Single-use and rotated. Reuse revokes the token family. Logout revokes the current token. Deactivation, role change, or password reset revokes all of a user's refresh tokens. Lifetimes TBD. | SRS-AUTH-004/005, SRS-TBD-01 |
| Permission checks | Named permissions evaluated server-side on every command and query, not only at the API boundary. | SRS-FR-007, SRS-AUTHZ-002/007 |
| Data scope | Lists apply scope filtering. Out-of-scope reads return 403, or 404 to avoid leaking existence. Scope rules per role are TBD. | SRS-FR-008, SRS-AUTHZ-003/008, SRS-TBD-04 |
| Sensitive operations | Explicit permissions plus audit for posting, payments, invoice cancel/credit, permission changes, contract status changes, AI requests. | SRS-AUTHZ-009 |
| Rate limiting | Required, with thresholds TBD. Stricter limits on `/auth/*` for brute-force protection. A `429` with `Retry-After` is a Recommendation, outside the SRS error model. | SRS-NFR-002, SRS-API-014 |
| CORS | Configured with an explicit origin allow-list. Values TBD. | SRS-API-014 |
| Security headers | Configured. Values TBD. Recommendation: `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `Cache-Control: no-store` on auth and financial responses. | SRS-API-014, SRS-NFR-001 |
| Input safety | Structural validation at the boundary. Protection against injection/XSS. CSRF only where cookies are used (not with bearer tokens). Unknown fields are rejected. | SRS-NFR-001, SRS-API-003 |
| File upload security | Type allow-list, size limits, content verification, executable rejection. Scanning is TBD. | SRS-DOC-004 |
| Sensitive data protection | Passwords hashed by Identity and never returned or audited. Tokens never in audit or logs. No secrets, full financial payloads, or PII in logs. Query-string tokens (SignalR) are excluded from logs. | SRS-AUD-007, SRS-NFR-012 |
| Errors | Uniform envelope. No stack traces or sensitive data. Generic login failure. | SRS-ERR-001, SRS-AUTH-008 |
| Correlation IDs | Propagated across request, event, job, and audit. Returned in header and body. | SRS-NFR-011 |
| Audit | Audit is written in the same transaction as the audited operation and is append-only. | SRS-AUD-004/005 |
| Idempotency and concurrency | See §9 and §10. | SRS-API-009/010 |
| AI data isolation | AI context is built only from data the requester may read. The provider receives the minimum necessary data. The model has no tools and cannot change state. Prompt-injection delimiting. Output sanitized and numerically validated. Results retrievable only by the requester. | SRS-AI-002/005/007/008/009, SRS-AUTHZ-006 |
| Real-time | Authenticated hub. Server-derived groups. Recipient-specific payloads. | SRS-RT-002/003/004 |
| Time | All timestamps stored in UTC. Display timezone TBD. | SRS-NFR-015 |

Any security value or policy not in this table is **TBD**. The SRS does not define additional security policies and none are invented here.

---

## 32. API Traceability Matrix

Endpoint IDs (`Exxx`) resolve in §33. "Method" is the HTTP method of the principal endpoint (or "various"). Requirements with no HTTP endpoint are marked `N/A — Internal/Infrastructure requirement`.

### 32.1 Functional Requirements (SRS-FR-001 → 085)

| SRS ID | Requirement | Endpoint(s) | Method | Notes |
| --- | --- | --- | --- | --- |
| SRS-FR-001 | Create user account | E006 `/users` | POST | Also E007, E008. |
| SRS-FR-002 | Sign in | E001 `/auth/login` | POST | |
| SRS-FR-003 | Sign out / invalidate | E003 `/auth/logout` | POST | E002 rotation. |
| SRS-FR-004 | Deactivate account | E009 `/users/{id}/deactivate` | POST | E010 reactivation is a Recommendation. |
| SRS-FR-005 | Assign role | E012, E013, E011 | POST/DELETE/GET | Multi-role TBD. |
| SRS-FR-006 | Manage permissions | E014–E020 | various | Catalog TBD. |
| SRS-FR-007 | Enforce authorization on every operation | N/A — Internal/Infrastructure requirement | — | Applied on all endpoints; E004 exposes effective permissions. |
| SRS-FR-008 | Enforce data scope | N/A — Internal/Infrastructure requirement | — | Applied on all list endpoints; scope rules TBD. |
| SRS-FR-009 | Manage departments | E021–E026 | various | |
| SRS-FR-010 | Manage employees | E027–E030 | various | |
| SRS-FR-011 | Employee status | E031, E032, E033 | POST/GET | Soft block TBD. |
| SRS-FR-012 | Create lead | E035 `/leads` | POST | E034, E036, E037. |
| SRS-FR-013 | Update lead status | E038–E041 | POST | E041 TBD. |
| SRS-FR-014 | Create opportunity | E043 `/opportunities` | POST | E042, E044, E045. |
| SRS-FR-015 | Update opportunity stage | E046, E047, E048 | POST | |
| SRS-FR-016 | Convert opportunity to client | E050 `/opportunities/{id}/convert-to-client` | POST | E049 match check. |
| SRS-FR-017 | Manage client | E051–E056 | various | |
| SRS-FR-018 | Record CRM activity | E058, E059, E060 | POST/GET | |
| SRS-FR-019 | Client deletion protection | E057 `DELETE /clients/{id}` | DELETE | 409 on history. |
| SRS-FR-020 | Create contract | E068 `/contracts` | POST | E067, E069, E070. |
| SRS-FR-021 | Add contracted services | E077–E082 | various | Billing basis TBD. |
| SRS-FR-022 | Contract lifecycle | E071–E075 | POST | Proposed lifecycle; approval TBD. |
| SRS-FR-023 | Maintain service catalog | E061–E066 | various | |
| SRS-FR-024 | Contract change audit | E076 `/contracts/{id}/history`, E189/E190 | GET | Audit written internally. |
| SRS-FR-025 | Create assignment | E084 `/assignments` | POST | E083, E085; creator role TBD. |
| SRS-FR-026 | Assign/reassign manager | E086 `/assignments/{id}/assign-manager` | POST | |
| SRS-FR-027 | Create task | E093 `/tasks` | POST | E092, E094, E095. |
| SRS-FR-028 | Assign task | E096 `/tasks/{id}/assign` | POST | |
| SRS-FR-029 | Update task status | E097 `/tasks/{id}/status` | POST | E098 history. |
| SRS-FR-030 | Workload view | E099 `/workload` | GET | |
| SRS-FR-031 | Assignment progress | E091 `/assignments/{id}/progress` | GET | Method TBD. |
| SRS-FR-032 | Complete assignment | E090 `/assignments/{id}/complete` | POST | |
| SRS-FR-033 | Upload document | E101 `/documents` | POST | |
| SRS-FR-034 | Download/view document | E105, E102, E103 | GET | |
| SRS-FR-035 | Record timesheet entry | E109–E113 | various | Applicability TBD. |
| SRS-FR-036 | Review timesheet | E114, E115 | POST | Workflow TBD. |
| SRS-FR-037 | Create invoice | E117 `/invoices` | POST | E116, E118, E119, E121–E124. |
| SRS-FR-038 | Calculate invoice total | E117, E119, E120 | POST/PUT | Backend-only calculation. |
| SRS-FR-039 | Issue invoice | E125 `/invoices/{id}/issue` | POST | |
| SRS-FR-040 | Invoice status | E118, E128 | GET | Derived, never client-set. |
| SRS-FR-041 | Cancel/credit invoice | E126 `/cancel`, E127 `/credit` | POST | Credit policy TBD. |
| SRS-FR-042 | Record payment | E130 `/invoices/{id}/payments` | POST | E131–E133. |
| SRS-FR-043 | Remaining balance | E128, E118 | GET | |
| SRS-FR-044 | Overdue detection | N/A — Internal/Infrastructure requirement | — | Scheduled job. Result visible via E116 `overdue`. |
| SRS-FR-045 | Reverse payment | E134 `/payments/{id}/reverse` | POST | |
| SRS-FR-046 | Record expense | E141 `/expenses` | POST | E140, E142, E143. |
| SRS-FR-047 | Categorize expense | E135–E139, E141 | various | |
| SRS-FR-048 | Link expense context | E141, E143 | POST/PUT | |
| SRS-FR-049 | Expense status | E144, E145 | POST | Approval TBD. |
| SRS-FR-050 | Supporting document | E101 (`entityType=Expense`), E102 | POST/GET | |
| SRS-FR-051 | Manage chart of accounts | E146–E151 | various | |
| SRS-FR-052 | Create journal entry | E153 `/journal-entries` | POST | E152, E154, E155, E156, E160–E163. |
| SRS-FR-053 | Validate balance | E157 `/validate`; enforced in E158 | POST | |
| SRS-FR-054 | Post journal entry | E158 `/journal-entries/{id}/post` | POST | |
| SRS-FR-055 | Protect posted entries | E155/E156/E161–E163 return 409 for Posted; E159 reverse | various | Proposed (BRP-01). |
| SRS-FR-056 | General ledger view | E165 `/ledger/accounts/{accountId}` | GET | |
| SRS-FR-057 | Account balances | E166, E167 | GET | |
| SRS-FR-058 | Trial balance | E168 `/trial-balance` | GET | |
| SRS-FR-059 | Source traceability | E164, E129, E165 (source refs) | GET | |
| SRS-FR-060 | Revenue report | E170 | GET | |
| SRS-FR-061 | Expense report | E171 | GET | |
| SRS-FR-062 | Profit & Loss | E172 | GET | |
| SRS-FR-063 | Accounts Receivable | E173 | GET | Buckets TBD. |
| SRS-FR-064 | Accounts Payable | E174 | GET | TBD, reserved. |
| SRS-FR-065 | Cash Flow | E175 | GET | Method TBD. |
| SRS-FR-066 | Trial Balance report | E176 | GET | |
| SRS-FR-067 | Financial KPIs | E177 | GET | |
| SRS-FR-068 | Operational KPIs | E178 | GET | |
| SRS-FR-069 | Role dashboards | E180–E183 | GET | |
| SRS-FR-070 | Employee/task performance | E100 | GET | Could Have; metrics TBD. |
| SRS-FR-071 | Financial Analysis | E195 `/ai/financial-analysis` | POST | Async 202. |
| SRS-FR-072 | Expense Anomaly Detection | E196 | POST | |
| SRS-FR-073 | Cash Flow Forecasting | E197 | POST | |
| SRS-FR-074 | Report Summarization | E198 | POST | |
| SRS-FR-075 | AI authorization enforcement | E195–E201 | various | Scope enforced at request and execution. |
| SRS-FR-076 | AI numeric integrity | E195–E198, E201 | various | `validation` block. Validation itself is internal. |
| SRS-FR-077 | Real-time notification delivery | §26 SignalR hub `/hubs/notifications`; E184 for recovery | — | Not REST. |
| SRS-FR-078 | Notification persistence & history | E184–E188 | GET/POST | |
| SRS-FR-079 | Notification preferences | TBD — Requires Architectural/Product Decision | — | OQ-04; no endpoint. |
| SRS-FR-080 | Business event handling | N/A — Internal/Infrastructure requirement | — | |
| SRS-FR-081 | Audit recording | N/A — Internal/Infrastructure requirement | — | |
| SRS-FR-082 | Audit review | E189, E190 | GET | Reviewer roles TBD. |
| SRS-FR-083 | Background processing | E191–E194, E179, E195–E201 | various | |
| SRS-FR-084 | Dashboard live refresh | §26 (`DashboardRefreshRequested`) | — | Could Have; not REST. |
| SRS-FR-085 | Internal chat | N/A — Internal/Infrastructure requirement | — | Won't Have. |

### 32.2 Authentication & Authorization

| SRS ID | Requirement | Endpoint(s) | Method | Notes |
| --- | --- | --- | --- | --- |
| SRS-AUTH-001 | Credential-pair login, no self-registration | E001, E006 | POST | No registration endpoint exists. |
| SRS-AUTH-002 | Access + refresh token on login | E001, E002 | POST | |
| SRS-AUTH-003 | Token lifetimes | TBD — Requires Architectural/Product Decision | — | SRS-TBD-01. |
| SRS-AUTH-004 | Single-use rotating refresh tokens | E002 | POST | |
| SRS-AUTH-005 | Logout/deactivation revoke refresh tokens | E003, E009, E005, E012, E013 | POST/DELETE | Access-token revocation check TBD. |
| SRS-AUTH-006 | Password policy / reset | E005 (change only) | POST | Reset and forced change: TBD. |
| SRS-AUTH-007 | Account statuses | E001, E007, E009, E010 | various | Unlock action TBD. |
| SRS-AUTH-008 | Failed-login handling | E001 | POST | Generic 401. Lockout threshold TBD. |
| SRS-AUTH-009 | Security events audited | N/A — Internal/Infrastructure requirement | — | Review via E189. |
| SRS-AUTH-010 | Claims + server-side permissions | E004 | GET | |
| SRS-AUTH-011 | Real-time auth with same token | §26 | — | |
| SRS-AUTHZ-001 | Role-based access | E011–E013, E014–E017 | various | Multi-role TBD. |
| SRS-AUTHZ-002 | Permission-based access | E018–E020 | various | Catalog TBD. |
| SRS-AUTHZ-003 | Data ownership | All list endpoints (scope) | — | Rules TBD; no dedicated endpoint. |
| SRS-AUTHZ-004 | Department-based access | TBD — Requires Architectural/Product Decision | — | |
| SRS-AUTHZ-005 | Financial data protection | E116–E145, E146–E179 | various | Permission and scope enforced. |
| SRS-AUTHZ-006 | AI data scope | E195–E201 | various | |
| SRS-AUTHZ-007 | Authorization at the application layer | N/A — Internal/Infrastructure requirement | — | |
| SRS-AUTHZ-008 | 401/403/404 semantics | N/A — Internal/Infrastructure requirement | — | See §7. |
| SRS-AUTHZ-009 | Sensitive operations need permissions and audit | E012, E020, E075, E126, E130, E134, E158, E195–E198 | POST/PUT | |
| SRS-AUTHZ-010 | Role/permission changes audited and notify | E012, E013, E020 | POST/PUT/DELETE | N-15 internal. |

### 32.3 Organization, CRM, Operations, Documents

| SRS ID | Requirement | Endpoint(s) | Method | Notes |
| --- | --- | --- | --- | --- |
| SRS-ORG-001 | Employee vs user account | E006, E028, E027 (`hasUserAccount`) | POST/GET | |
| SRS-ORG-002 | One department per employee | E028, E030 | POST/PUT | |
| SRS-ORG-003 | Department hierarchy | E021–E024 (`parentId`) | various | Depth TBD. |
| SRS-ORG-004 | Employee statuses | E031, E032 | POST | |
| SRS-ORG-005 | Validations; HR vs Admin | E028, E030, E012 | POST/PUT | |
| SRS-ORG-006 | Open tasks on deactivation | E031, E033 | POST/GET | Soft block TBD. |
| SRS-ORG-007 | Reporting line | E027 (`managerEmployeeId`), E028, E030 | various | Modelling TBD. |
| SRS-ORG-008 | Employee changes audited | N/A — Internal/Infrastructure requirement | — | Review via E189. |
| SRS-CRM-001 | Record owner | E034–E037, E042–E045, E051–E054, E067–E070 | various | Visibility TBD. |
| SRS-CRM-002 | Conversion rules | E043, E050 | POST | |
| SRS-CRM-003 | Contract has ≥1 service and valid dates | E068, E071, E078 | POST | |
| SRS-CRM-004 | Validated, attributed transitions | E038–E041, E046–E048, E071–E075 | POST | |
| SRS-CRM-005 | Client duplicate prevention | E035, E049, E050, E052 | POST/GET | Attributes TBD. |
| SRS-CRM-006 | Post-activation contract change audit | E070, E076, E080 | PUT/GET | Re-approval TBD. |
| SRS-CRM-007 | Service vs contracted service | E061–E066, E077–E082 | various | |
| SRS-OPS-001 | One assignment per contracted service | E084 | POST | Grouping TBD. |
| SRS-OPS-002 | Assignment statuses | E087–E090 | POST | |
| SRS-OPS-003 | Task attributes | E093, E095 | POST/PUT | |
| SRS-OPS-004 | Task transitions | E097 | POST | |
| SRS-OPS-005 | Deadline warning/overdue events | N/A — Internal/Infrastructure requirement | — | N-04/N-05 via §26; threshold TBD. |
| SRS-OPS-006 | Workload | E099 | GET | Effort attribute TBD. |
| SRS-OPS-007 | Derived progress | E091 | GET | Method TBD. |
| SRS-OPS-008 | Own-task rules | E092, E095–E097 | various | |
| SRS-OPS-009 | Documents/timesheets attach to tasks | E101, E109 | POST | |
| SRS-OPS-010 | Completion requires tasks done | E090 | POST | Billing trigger TBD. |
| SRS-OPS-011 | No assignments for Suspended/Terminated contracts | E084, E093 | POST | Validation. |
| SRS-DOC-001 | Document metadata and associations | E101–E104, E107, E108 | various | |
| SRS-DOC-002 | File storage strategy | TBD — Requires Architectural/Product Decision | — | API storage-agnostic. |
| SRS-DOC-003 | Access control via parent | E101–E108 | various | |
| SRS-DOC-004 | File validation | E101 | POST | Types/size TBD. |
| SRS-DOC-005 | Versioning | TBD — Requires Architectural/Product Decision | — | No endpoint. |
| SRS-DOC-006 | Audited, soft deletion | E101, E105, E106 | POST/GET/DELETE | |
| SRS-DOC-007 | Ownership/deletion rights | E104, E106 | PUT/DELETE | Roles TBD. |

### 32.4 Finance

| SRS ID | Requirement | Endpoint(s) | Method | Notes |
| --- | --- | --- | --- | --- |
| SRS-INV-001 | Invoice traceability to client/contract/service | E117, E118 | POST/GET | |
| SRS-INV-002 | Invoice lines | E121–E124, E117 | various | Tax/discount placement TBD. |
| SRS-INV-003 | Total = Subtotal + Tax − Discount | E117, E119, E120 | POST/PUT | Tax model TBD. |
| SRS-INV-004 | Rounding and precision | TBD — Requires Architectural/Product Decision | — | OQ-16. |
| SRS-INV-005 | Amount constraints | E117, E119, E120, E122 | POST/PUT | |
| SRS-INV-006 | Statuses; Draft editable | E119, E122–E126 | various | |
| SRS-INV-007 | Due date; Overdue definition | E125, E128 | POST/GET | |
| SRS-INV-008 | Remaining balance | E128, E118 | GET | |
| SRS-INV-009 | Partial/full/multiple/over payments | E130 | POST | Overpayment TBD. |
| SRS-INV-010 | Invoice numbering | E118 (read-only `invoiceNumber`) | GET | Format TBD. |
| SRS-INV-011 | Invoice operations audited, events raised | N/A — Internal/Infrastructure requirement | — | Review via E189. |
| SRS-INV-012 | Accounting impact at issue vs payment | E125, E129 | POST/GET | Policy TBD (OQ-11). |
| SRS-INV-013 | Currency | TBD — Requires Architectural/Product Decision | — | |
| SRS-PAY-001 | Payment belongs to one invoice | E130, E131 | POST/GET | |
| SRS-PAY-002 | Payment attributes | E130 | POST | Method list TBD. |
| SRS-PAY-003 | Reversal compensating record | E134 | POST | |
| SRS-PAY-004 | Atomic recording | E130, E134 | POST | Internal guarantee. |
| SRS-PAY-005 | Amount validation | E130 | POST | |
| SRS-PAY-006 | Idempotent recording | E130 | POST | `Idempotency-Key`. |
| SRS-PAY-007 | Accounting impact | E130, E129 | POST/GET | Mapping TBD. |
| SRS-PAY-008 | Draft/Cancelled rejected | E130 | POST | |
| SRS-PAY-009 | Concurrent payments | E130, E134 | POST | Mechanism TBD. |
| SRS-EXP-001 | Expense attributes | E141, E143 | POST/PUT | |
| SRS-EXP-002 | Managed categories | E135–E139 | various | Initial list TBD. |
| SRS-EXP-003 | Expense statuses | E144, E145 | POST | Approval TBD. |
| SRS-EXP-004 | Accounting impact | E141 | POST | Recognition point TBD. |
| SRS-EXP-005 | Feeds reports and anomaly detection | E171, E172, E196 | GET/POST | |
| SRS-EXP-006 | Expense changes audited | E141, E143 | POST/PUT | |
| SRS-ACC-001 | Accounting is the trusted source | E165–E176 | GET | |
| SRS-ACC-002 | Chart of accounts | E146–E151 | various | Seed TBD. |
| SRS-ACC-003 | Journal entry attributes | E152–E155 | various | |
| SRS-ACC-004 | Journal entry lines | E153, E160–E163 | various | |
| SRS-ACC-005 | General ledger | E165 | GET | |
| SRS-ACC-006 | Account balance | E166, E167 | GET | |
| SRS-ACC-007 | Trial balance | E168, E176 | GET | |
| SRS-ACC-008 | Fiscal periods | TBD — Requires Architectural/Product Decision | — | No endpoint. |
| SRS-ACC-009 | Auto-generated and manual entries | E153, E152 (`sourceType`) | POST/GET | |
| SRS-ACC-010 | Financial flow | E165–E176, E169 | GET | |
| SRS-JE-001 | Balanced, ≥2 lines | E153, E157, E158 | POST | |
| SRS-JE-002 | Draft editable, Posted immutable | E155, E156, E161–E163 | PUT/DELETE | |
| SRS-JE-003 | Reversal instead of edit | E159 | POST | Proposed/TBD. |
| SRS-JE-004 | Atomic posting | E158 | POST | |
| SRS-JE-005 | Unbalanced rejected with difference | E157, E158 | POST | |
| SRS-JE-006 | JournalEntryPosted / N-11 | E158 (event internal) | POST | |
| SRS-JE-007 | Posting date vs entry date | TBD — Requires Architectural/Product Decision | — | |
| SRS-JE-008 | Entry numbering | E154 (read-only `entryNumber`) | GET | Scheme TBD. |
| SRS-INT-001 | Atomic financial operations | E125, E130, E134, E158, E159 | POST | Internal guarantee. |
| SRS-INT-002 | Backend-only calculations | E117, E119, E120, E130 | POST/PUT | Client totals rejected. |
| SRS-INT-003 | Reconciliation check | E169 | GET | Recommendation. |
| SRS-INT-004 | Trial balance verifiable | E168, E176 | GET | |
| SRS-INT-005 | Source references | E164, E165, E129 | GET | |
| SRS-INT-006 | Concurrency control | See §10; E119, E130, E134, E158 | various | Mechanism TBD. |
| SRS-INT-007 | Notification/AI failures do not corrupt operations | N/A — Internal/Infrastructure requirement | — | |
| SRS-INT-008 | Exact decimal types | N/A — Internal/Infrastructure requirement | — | Wire format TBD. |

### 32.5 Audit, AI, Background, Errors, API

| SRS ID | Requirement | Endpoint(s) | Method | Notes |
| --- | --- | --- | --- | --- |
| SRS-AUD-001 | Audit record contents | E189, E190 | GET | Recording is internal. |
| SRS-AUD-002 | Auditable operations | N/A — Internal/Infrastructure requirement | — | Review via E189. |
| SRS-AUD-003 | Audit answers who/what/when/which/what changed | E189, E190 | GET | |
| SRS-AUD-004 | Audit in the same transaction | N/A — Internal/Infrastructure requirement | — | |
| SRS-AUD-005 | Append-only | N/A — Internal/Infrastructure requirement | — | No write endpoints. |
| SRS-AUD-006 | Audit review filters | E189 | GET | Reviewer roles TBD. |
| SRS-AUD-007 | No sensitive values | N/A — Internal/Infrastructure requirement | — | |
| SRS-AUD-008 | Audit framework | TBD — Requires Architectural/Product Decision | — | |
| SRS-AUD-009 | Retention | TBD — Requires Architectural/Product Decision | — | |
| SRS-AI-001 | Figures from backend calculations | E195–E198, E201 | POST/GET | |
| SRS-AI-002 | Scoped context | E195–E198 | POST | |
| SRS-AI-003 | Facts vs commentary | E201, E193 | GET | Result schema. |
| SRS-AI-004 | Response validation | E201 (`validation`) | GET | Reject vs flag TBD. |
| SRS-AI-005 | Unauthorized request handling | E195–E198 | POST | 403 without disclosure. |
| SRS-AI-006 | AI failure behaviour | E192, E200, E195–E198 | GET/POST | |
| SRS-AI-007 | Prompt-injection | N/A — Internal/Infrastructure requirement | — | Untrusted `question` field. |
| SRS-AI-008 | Sensitive data protection | N/A — Internal/Infrastructure requirement | — | Policy TBD. |
| SRS-AI-009 | AI cannot write | E195–E201 | — | No mutating AI endpoints. |
| SRS-AI-010 | AI requests audited | N/A — Internal/Infrastructure requirement | — | Result persistence TBD. |
| SRS-BG-001 | Job record | E191, E192 | GET | |
| SRS-BG-002 | Authorization context at execution | E179, E195–E198 | POST | |
| SRS-BG-003 | Retry | N/A — Internal/Infrastructure requirement | — | Counts TBD. |
| SRS-BG-004 | Idempotent jobs | N/A — Internal/Infrastructure requirement | — | |
| SRS-BG-005 | Result retrievable | E193, E201 | GET | Retention TBD. |
| SRS-BG-006 | Notify and poll | E192, E200, E188 | GET | N-17. |
| SRS-BG-007 | Library/hosting | TBD — Requires Architectural/Product Decision | — | Cancellation E194 depends on it. |
| SRS-ERR-001 | Uniform error structure | N/A — Internal/Infrastructure requirement | — | See §6/§7. |
| SRS-ERR-002 | All field errors together | N/A — Internal/Infrastructure requirement | — | `details[]`. |
| SRS-ERR-003 | No partial state on error | N/A — Internal/Infrastructure requirement | — | |
| SRS-API-001 | REST with explicit actions | All | — | §2, §5. |
| SRS-API-002 | DTOs, no entity leakage | All | — | |
| SRS-API-003 | Validation layers | All | — | |
| SRS-API-004 | Pagination | All list endpoints | GET | Sizes TBD. |
| SRS-API-005 | Filtering/sorting/search | All list endpoints | GET | |
| SRS-API-006 | Bearer authentication | All except E001, E002 | — | |
| SRS-API-007 | Permission per operation | All | — | |
| SRS-API-008 | Versioning | All (`/api/v1`) | — | Mechanism TBD. |
| SRS-API-009 | Idempotency | E117, E130, E134, E158, E159 | POST | §9. |
| SRS-API-010 | Concurrency | §10 | — | Mechanism TBD. |
| SRS-API-011 | Format consistency | All | — | §5. |
| SRS-API-012 | Single real-time endpoint | §26 | — | |
| SRS-API-013 | Machine-readable description | E205 | GET | Recommendation. |
| SRS-API-014 | CORS/headers/rate limiting | N/A — Internal/Infrastructure requirement | — | §31, values TBD. |

---

## 33. Complete Endpoint Inventory

Permissions are **Recommendations** (SRS-TBD-03). Roles in "Auth" follow the legend in §1: `(TBD)` marks candidates not defined by the SRS. "Any" means any authenticated user.

| # | Method | Endpoint | Auth | Permission | Purpose |
| -: | --- | --- | --- | --- | --- |
| **Authentication** | | | | | |
| E001 | POST | `/api/v1/auth/login` | Public | — | Sign in |
| E002 | POST | `/api/v1/auth/refresh` | Public (refresh token) | — | Rotate tokens |
| E003 | POST | `/api/v1/auth/logout` | Any | — | Revoke refresh token |
| E004 | GET | `/api/v1/auth/me` | Any | — | Current user and permissions |
| E005 | POST | `/api/v1/auth/change-password` | Any | — | Change own password |
| **Users, Roles & Permissions** | | | | | |
| E006 | POST | `/api/v1/users` | Admin | `Users.Create` | Create user account |
| E007 | GET | `/api/v1/users` | Admin | `Users.Read` | List users |
| E008 | GET | `/api/v1/users/{id}` | Admin | `Users.Read` | Get user |
| E009 | POST | `/api/v1/users/{id}/deactivate` | Admin | `Users.Deactivate` | Deactivate account |
| E010 | POST | `/api/v1/users/{id}/activate` | Admin | `Users.Activate` | Reactivate account |
| E011 | GET | `/api/v1/users/{id}/roles` | Admin | `Users.Read` | List user roles |
| E012 | PUT | `/api/v1/users/{id}/roles` | Admin | `Users.AssignRole` | Replace assigned roles |
| E013 | DELETE | `/api/v1/users/{id}/roles/{roleId}` | Admin | `Identity.Users.Update` | Remove role; cannot remove a user's only role or the last active Admin |
| E014 | GET | `/api/v1/roles` | Admin | `Roles.Read` | List roles |
| E015 | POST | `/api/v1/roles` | Admin | `Roles.Manage` | Create role |
| E016 | GET | `/api/v1/roles/{id}` | Admin | `Roles.Read` | Get role |
| E017 | PUT | `/api/v1/roles/{id}` | Admin | `Roles.Manage` | Update role |
| E018 | GET | `/api/v1/permissions` | Admin | `Permissions.Read` | List permission catalog |
| E019 | GET | `/api/v1/permissions/by-role/{roleId}` | Admin | `Permissions.Read` | Role permissions |
| E020 | PUT | `/api/v1/roles/{id}/permissions` | Admin | `Permissions.Manage` | Replace role permissions |
| **Organization & Employees** | | | | | |
| E021 | GET | `/api/v1/departments` | HR, Admin/MGT (TBD) | `Departments.Read` | List departments |
| E022 | POST | `/api/v1/departments` | HR | `Departments.Manage` | Create department |
| E023 | GET | `/api/v1/departments/{id}` | HR, Admin/MGT (TBD) | `Departments.Read` | Get department |
| E024 | PUT | `/api/v1/departments/{id}` | HR | `Departments.Manage` | Update department |
| E025 | POST | `/api/v1/departments/{id}/deactivate` | HR | `Departments.Manage` | Deactivate department |
| E026 | POST | `/api/v1/departments/{id}/activate` | HR | `Departments.Manage` | Activate department |
| E027 | GET | `/api/v1/employees` | HR; Admin/MGT/MGR (TBD) | `Employees.Read` | List employees |
| E028 | POST | `/api/v1/employees` | HR | `Employees.Manage` | Create employee |
| E029 | GET | `/api/v1/employees/{id}` | HR; others (TBD) | `Employees.Read` | Get employee |
| E030 | PUT | `/api/v1/employees/{id}` | HR | `Employees.Manage` | Update employee |
| E031 | POST | `/api/v1/employees/{id}/deactivate` | HR | `Employees.Deactivate` | Deactivate employee |
| E032 | POST | `/api/v1/employees/{id}/activate` | HR | `Employees.Deactivate` | Activate employee |
| E033 | GET | `/api/v1/employees/{id}/open-tasks` | HR; MGR for direct reports | `Organization.EmployeesRead`, `Operations.TasksRead` | Paginated open tasks; managers are limited to direct reports |
| **CRM — Leads** | | | | | |
| E034 | GET | `/api/v1/leads` | Sales; MGT/MGR (TBD) | `Leads.Read` | List leads |
| E035 | POST | `/api/v1/leads` | Sales | `Leads.Create` | Create lead |
| E036 | GET | `/api/v1/leads/{id}` | Sales; others (TBD) | `Leads.Read` | Get lead |
| E037 | PUT | `/api/v1/leads/{id}` | Sales | `Leads.Update` | Update lead |
| E038 | POST | `/api/v1/leads/{id}/contact` | Sales | `Leads.Update` | Mark contacted |
| E039 | POST | `/api/v1/leads/{id}/qualify` | Sales | `Leads.Qualify` | Qualify lead |
| E040 | POST | `/api/v1/leads/{id}/disqualify` | Sales | `Leads.Qualify` | Disqualify lead |
| E041 | POST | `/api/v1/leads/{id}/reopen` | Sales (TBD) | `Leads.Update` | Reopen lead (TBD) |
| **CRM — Opportunities** | | | | | |
| E042 | GET | `/api/v1/opportunities` | Sales; others (TBD) | `Opportunities.Read` | List opportunities |
| E043 | POST | `/api/v1/opportunities` | Sales | `Opportunities.Create` | Create from qualified lead |
| E044 | GET | `/api/v1/opportunities/{id}` | Sales; others (TBD) | `Opportunities.Read` | Get opportunity |
| E045 | PUT | `/api/v1/opportunities/{id}` | Sales | `Opportunities.Update` | Update opportunity |
| E046 | POST | `/api/v1/opportunities/{id}/stage` | Sales | `Opportunities.Update` | Move stage |
| E047 | POST | `/api/v1/opportunities/{id}/win` | Sales | `Opportunities.Update` | Mark Won |
| E048 | POST | `/api/v1/opportunities/{id}/lose` | Sales | `Opportunities.Update` | Mark Lost |
| E049 | GET | `/api/v1/opportunities/{id}/client-matches` | Sales | `Opportunities.Convert` | Find matching clients |
| E050 | POST | `/api/v1/opportunities/{id}/convert-to-client` | Sales | `Opportunities.Convert` | Convert to client |
| **CRM — Clients** | | | | | |
| E051 | GET | `/api/v1/clients` | Sales, Finance (view); others (TBD) | `Clients.Read` | List clients |
| E052 | POST | `/api/v1/clients` | Sales | `Clients.Create` | Create client |
| E053 | GET | `/api/v1/clients/{id}` | Sales, Finance (view) | `Clients.Read` | Get client |
| E054 | PUT | `/api/v1/clients/{id}` | Sales | `Clients.Update` | Update client |
| E055 | POST | `/api/v1/clients/{id}/activate` | Sales | `Clients.Update` | Activate client |
| E056 | POST | `/api/v1/clients/{id}/deactivate` | Sales | `Clients.Update` | Deactivate client |
| E057 | DELETE | `/api/v1/clients/{id}` | Sales (TBD) | `Clients.Delete` | Delete client without history |
| **CRM — Activities** | | | | | |
| E058 | POST | `/api/v1/crm-activities` | Sales | `CrmActivities.Create` | Record activity |
| E059 | GET | `/api/v1/crm-activities` | Sales; MGT (TBD) | `CrmActivities.Read` | Activity history |
| E060 | GET | `/api/v1/crm-activities/{id}` | Sales; MGT (TBD) | `CrmActivities.Read` | Get activity |
| **Services** | | | | | |
| E061 | GET | `/api/v1/services` | MGT; Sales/MGR/FIN (TBD) | `Services.Read` | List service catalog |
| E062 | POST | `/api/v1/services` | Management | `Services.Manage` | Create service |
| E063 | GET | `/api/v1/services/{id}` | MGT; others (TBD) | `Services.Read` | Get service |
| E064 | PUT | `/api/v1/services/{id}` | Management | `Services.Manage` | Update service |
| E065 | POST | `/api/v1/services/{id}/activate` | Management | `Services.Manage` | Activate service |
| E066 | POST | `/api/v1/services/{id}/deactivate` | Management | `Services.Manage` | Deactivate service |
| **Contracts** | | | | | |
| E067 | GET | `/api/v1/contracts` | Sales; MGT/FIN/MGR (TBD) | `Contracts.Read` | List contracts |
| E068 | POST | `/api/v1/contracts` | Sales | `Contracts.Create` | Create draft contract |
| E069 | GET | `/api/v1/contracts/{id}` | Sales; others (TBD) | `Contracts.Read` | Get contract |
| E070 | PUT | `/api/v1/contracts/{id}` | Sales | `Contracts.Update` | Update contract |
| E071 | POST | `/api/v1/contracts/{id}/activate` | Sales, Management | `Contracts.ChangeStatus` | Activate contract |
| E072 | POST | `/api/v1/contracts/{id}/suspend` | Sales, Management | `Contracts.ChangeStatus` | Suspend contract |
| E073 | POST | `/api/v1/contracts/{id}/resume` | Sales, Management | `Contracts.ChangeStatus` | Resume contract |
| E074 | POST | `/api/v1/contracts/{id}/complete` | Sales, Management | `Contracts.ChangeStatus` | Complete contract |
| E075 | POST | `/api/v1/contracts/{id}/terminate` | Sales, Management | `Contracts.ChangeStatus` | Terminate contract |
| E076 | GET | `/api/v1/contracts/{id}/history` | Sales, MGT, FIN, Admin (TBD) | `Contracts.ReadHistory` | Contract change history |
| E077 | GET | `/api/v1/contracts/{contractId}/services` | Sales; others (TBD) | `Contracts.Read` | List contracted services |
| E078 | POST | `/api/v1/contracts/{contractId}/services` | Sales | `ContractedServices.Manage` | Add contracted service |
| E079 | GET | `/api/v1/contracts/{contractId}/services/{contractedServiceId}` | Sales; others (TBD) | `Contracts.Read` | Get contracted service |
| E080 | PUT | `/api/v1/contracts/{contractId}/services/{contractedServiceId}` | Sales | `ContractedServices.Manage` | Update contracted service |
| E081 | DELETE | `/api/v1/contracts/{contractId}/services/{contractedServiceId}` | Sales | `ContractedServices.Manage` | Remove contracted service (Draft) |
| E082 | POST | `/api/v1/contracts/{contractId}/services/{contractedServiceId}/cancel` | Sales, MGT (TBD) | `ContractedServices.Manage` | Cancel contracted service |
| **Assignments** | | | | | |
| E083 | GET | `/api/v1/assignments` | Manager; MGT/FIN (TBD) | `Assignments.Read` | List assignments |
| E084 | POST | `/api/v1/assignments` | Management; Sales/Manager (TBD) | `Assignments.Create` | Create assignment |
| E085 | GET | `/api/v1/assignments/{id}` | Manager; others (TBD) | `Assignments.Read` | Get assignment |
| E086 | POST | `/api/v1/assignments/{id}/assign-manager` | Management | `Assignments.AssignManager` | Assign/reassign manager |
| E087 | POST | `/api/v1/assignments/{id}/hold` | Manager (own), Management | `Assignments.ChangeStatus` | Put on hold |
| E088 | POST | `/api/v1/assignments/{id}/resume` | Manager (own), Management | `Assignments.ChangeStatus` | Resume |
| E089 | POST | `/api/v1/assignments/{id}/cancel` | Manager (own), Management | `Assignments.ChangeStatus` | Cancel |
| E090 | POST | `/api/v1/assignments/{id}/complete` | Manager (own) | `Assignments.Complete` | Complete assignment |
| E091 | GET | `/api/v1/assignments/{id}/progress` | Manager (own); MGT (TBD) | `Assignments.Read` | Assignment progress |
| **Tasks, Workload, Performance** | | | | | |
| E092 | GET | `/api/v1/tasks` | Employee (own), Manager (own), MGT (TBD) | `Tasks.Read` | List tasks in scope |
| E093 | POST | `/api/v1/tasks` | Manager | `Tasks.Create` | Create task |
| E094 | GET | `/api/v1/tasks/{id}` | Employee (own), Manager | `Tasks.Read` | Get task |
| E095 | PUT | `/api/v1/tasks/{id}` | Manager | `Tasks.Update` | Update task |
| E096 | POST | `/api/v1/tasks/{id}/assign` | Manager | `Tasks.Assign` | Assign task |
| E097 | POST | `/api/v1/tasks/{id}/status` | Employee (own), Manager | `Tasks.UpdateStatus` | Change task status |
| E098 | GET | `/api/v1/tasks/{id}/status-history` | Employee (own), Manager | `Tasks.Read` | Task status history |
| E099 | GET | `/api/v1/workload` | Manager; MGT (TBD) | `Workload.Read` | Workload per employee |
| E100 | GET | `/api/v1/performance/employees/{employeeId}` | Manager | `Performance.Read` | Employee performance (Could) |
| **Documents** | | | | | |
| E101 | POST | `/api/v1/documents` | Employee, Manager, Finance | `Documents.Upload` | Upload document |
| E102 | GET | `/api/v1/documents` | Per parent entity | `Documents.Read` | List documents of entity |
| E103 | GET | `/api/v1/documents/{id}` | Per parent entity | `Documents.Read` | Document metadata |
| E104 | PUT | `/api/v1/documents/{id}` | Uploader, Manager, Admin (TBD) | `Documents.Manage` | Update metadata |
| E105 | GET | `/api/v1/documents/{id}/content` | Per parent entity | `Documents.Read` | Download file |
| E106 | DELETE | `/api/v1/documents/{id}` | Uploader, Manager, Admin (TBD) | `Documents.Delete` | Soft-delete document |
| E107 | POST | `/api/v1/documents/{id}/associations` | Employee, Manager, Finance | `Documents.Upload` | Add association |
| E108 | DELETE | `/api/v1/documents/{id}/associations/{associationId}` | Employee, Manager, Finance | `Documents.Upload` | Remove association |
| **Timesheets** | | | | | |
| E109 | POST | `/api/v1/timesheets` | Employee | `Timesheets.Create` | Create entry |
| E110 | GET | `/api/v1/timesheets` | Employee (own), Manager; FIN (TBD) | `Timesheets.Read` | List entries |
| E111 | GET | `/api/v1/timesheets/{id}` | Employee (own), Manager | `Timesheets.Read` | Get entry |
| E112 | PUT | `/api/v1/timesheets/{id}` | Employee (own) | `Timesheets.Create` | Update draft entry |
| E113 | POST | `/api/v1/timesheets/{id}/submit` | Employee (own) | `Timesheets.Submit` | Submit entry |
| E114 | POST | `/api/v1/timesheets/{id}/approve` | Manager (workflow TBD) | `Timesheets.Review` | Approve entry |
| E115 | POST | `/api/v1/timesheets/{id}/reject` | Manager (workflow TBD) | `Timesheets.Review` | Reject entry |
| **Invoices** | | | | | |
| E116 | GET | `/api/v1/invoices` | Finance, Management (view); others (TBD) | `Invoices.Read` | List invoices |
| E117 | POST | `/api/v1/invoices` | Finance | `Invoices.Create` | Create draft invoice |
| E118 | GET | `/api/v1/invoices/{id}` | Finance, Management (view) | `Invoices.Read` | Get invoice |
| E119 | PUT | `/api/v1/invoices/{id}` | Finance | `Invoices.Update` | Update draft header |
| E120 | POST | `/api/v1/invoices/calculate` | Finance | `Invoices.Create` | Preview totals |
| E121 | GET | `/api/v1/invoices/{id}/lines` | Finance, Management (view) | `Invoices.Read` | List lines |
| E122 | POST | `/api/v1/invoices/{id}/lines` | Finance | `Invoices.Update` | Add line |
| E123 | PUT | `/api/v1/invoices/{id}/lines/{lineId}` | Finance | `Invoices.Update` | Update line |
| E124 | DELETE | `/api/v1/invoices/{id}/lines/{lineId}` | Finance | `Invoices.Update` | Remove line |
| E125 | POST | `/api/v1/invoices/{id}/issue` | Finance | `Invoices.Issue` | Issue invoice |
| E126 | POST | `/api/v1/invoices/{id}/cancel` | Finance | `Invoices.Cancel` | Cancel invoice |
| E127 | POST | `/api/v1/invoices/{id}/credit` | Finance | `Invoices.Credit` | Credit invoice (policy TBD) |
| E128 | GET | `/api/v1/invoices/{id}/balance` | Finance, Management (view) | `Invoices.Read` | Remaining balance and status |
| E129 | GET | `/api/v1/invoices/{id}/journal-entries` | Finance, Management (view) | `JournalEntries.Read` | Invoice accounting trace |
| **Payments** | | | | | |
| E130 | POST | `/api/v1/invoices/{invoiceId}/payments` | Finance | `Payments.Record` | Record payment |
| E131 | GET | `/api/v1/invoices/{invoiceId}/payments` | Finance, Management (view) | `Payments.Read` | Payments of invoice |
| E132 | GET | `/api/v1/payments` | Finance, Management (view) | `Payments.Read` | List payments |
| E133 | GET | `/api/v1/payments/{paymentId}` | Finance, Management (view) | `Payments.Read` | Get payment |
| E134 | POST | `/api/v1/payments/{paymentId}/reverse` | Finance | `Payments.Reverse` | Reverse payment |
| **Expenses** | | | | | |
| E135 | GET | `/api/v1/expense-categories` | Finance, Management (view) | `ExpenseCategories.Read` | List categories |
| E136 | POST | `/api/v1/expense-categories` | Finance | `ExpenseCategories.Manage` | Create category |
| E137 | PUT | `/api/v1/expense-categories/{id}` | Finance | `ExpenseCategories.Manage` | Rename category |
| E138 | POST | `/api/v1/expense-categories/{id}/activate` | Finance | `ExpenseCategories.Manage` | Activate category |
| E139 | POST | `/api/v1/expense-categories/{id}/deactivate` | Finance | `ExpenseCategories.Manage` | Deactivate category |
| E140 | GET | `/api/v1/expenses` | Finance; Management (TBD) | `Expenses.Read` | List expenses |
| E141 | POST | `/api/v1/expenses` | Finance (others TBD) | `Expenses.Create` | Record expense |
| E142 | GET | `/api/v1/expenses/{id}` | Finance; Management (TBD) | `Expenses.Read` | Get expense |
| E143 | PUT | `/api/v1/expenses/{id}` | Finance | `Expenses.Update` | Update expense |
| E144 | POST | `/api/v1/expenses/{id}/approve` | Finance, Management (workflow TBD) | `Expenses.Approve` | Approve expense |
| E145 | POST | `/api/v1/expenses/{id}/reject` | Finance, Management (workflow TBD) | `Expenses.Approve` | Reject expense |
| **Accounting — Chart of Accounts** | | | | | |
| E146 | GET | `/api/v1/chart-of-accounts` | Finance, Management (view) | `Accounts.Read` | List accounts |
| E147 | POST | `/api/v1/chart-of-accounts` | Finance | `Accounts.Manage` | Create account |
| E148 | GET | `/api/v1/chart-of-accounts/{id}` | Finance, Management (view) | `Accounts.Read` | Get account |
| E149 | PUT | `/api/v1/chart-of-accounts/{id}` | Finance | `Accounts.Manage` | Update account |
| E150 | POST | `/api/v1/chart-of-accounts/{id}/activate` | Finance | `Accounts.Manage` | Activate account |
| E151 | POST | `/api/v1/chart-of-accounts/{id}/deactivate` | Finance | `Accounts.Manage` | Deactivate account |
| **Accounting — Journal Entries** | | | | | |
| E152 | GET | `/api/v1/journal-entries` | Finance, Management (view) | `JournalEntries.Read` | List entries |
| E153 | POST | `/api/v1/journal-entries` | Finance | `JournalEntries.Create` | Create draft entry |
| E154 | GET | `/api/v1/journal-entries/{id}` | Finance, Management (view) | `JournalEntries.Read` | Get entry |
| E155 | PUT | `/api/v1/journal-entries/{id}` | Finance | `JournalEntries.Update` | Update draft entry |
| E156 | DELETE | `/api/v1/journal-entries/{id}` | Finance | `JournalEntries.Delete` | Delete draft entry |
| E157 | POST | `/api/v1/journal-entries/{id}/validate` | Finance | `JournalEntries.Read` | Check balance |
| E158 | POST | `/api/v1/journal-entries/{id}/post` | Finance | `JournalEntries.Post` | Post entry |
| E159 | POST | `/api/v1/journal-entries/{id}/reverse` | Finance | `JournalEntries.Reverse` | Reverse posted entry (TBD) |
| E160 | GET | `/api/v1/journal-entries/{id}/lines` | Finance, Management (view) | `JournalEntries.Read` | List lines |
| E161 | POST | `/api/v1/journal-entries/{id}/lines` | Finance | `JournalEntries.Update` | Add line |
| E162 | PUT | `/api/v1/journal-entries/{id}/lines/{lineId}` | Finance | `JournalEntries.Update` | Update line |
| E163 | DELETE | `/api/v1/journal-entries/{id}/lines/{lineId}` | Finance | `JournalEntries.Update` | Remove line |
| E164 | GET | `/api/v1/journal-entries/{id}/source` | Finance, Management | `JournalEntries.Read` | Source transaction reference |
| **Accounting — Ledger, Balances, Trial Balance** | | | | | |
| E165 | GET | `/api/v1/ledger/accounts/{accountId}` | Finance, Management (view) | `Ledger.Read` | Account ledger |
| E166 | GET | `/api/v1/account-balances` | Finance, Management (view) | `Balances.Read` | Balances as of date |
| E167 | GET | `/api/v1/account-balances/{accountId}` | Finance, Management (view) | `Balances.Read` | Account balance as of date |
| E168 | GET | `/api/v1/trial-balance` | Finance, Management (view) | `TrialBalance.Read` | Trial balance |
| E169 | GET | `/api/v1/accounting/reconciliation` | Finance | `Accounting.Reconcile` | Receivables reconciliation |
| **Reports** | | | | | |
| E170 | GET | `/api/v1/reports/revenue` | Management, Finance | `Reports.Revenue.Read` | Revenue report |
| E171 | GET | `/api/v1/reports/expenses` | Management, Finance | `Reports.Expenses.Read` | Expense report |
| E172 | GET | `/api/v1/reports/profit-and-loss` | Management, Finance | `Reports.ProfitAndLoss.Read` | Profit & Loss |
| E173 | GET | `/api/v1/reports/accounts-receivable` | Finance, Management | `Reports.AccountsReceivable.Read` | Accounts Receivable and aging |
| E174 | GET | `/api/v1/reports/accounts-payable` | Finance (TBD) | `Reports.AccountsPayable.Read` | Accounts Payable (TBD) |
| E175 | GET | `/api/v1/reports/cash-flow` | Management, Finance | `Reports.CashFlow.Read` | Cash flow |
| E176 | GET | `/api/v1/reports/trial-balance` | Finance | `Reports.TrialBalance.Read` | Trial balance report |
| E177 | GET | `/api/v1/reports/financial-kpis` | Management | `Reports.FinancialKpis.Read` | Financial KPIs |
| E178 | GET | `/api/v1/reports/operational-kpis` | Management, Manager (scope) | `Reports.OperationalKpis.Read` | Operational KPIs |
| E179 | POST | `/api/v1/reports/generate` | Per report | `Reports.Generate` | Async report generation |
| **Dashboards** | | | | | |
| E180 | GET | `/api/v1/dashboards/management` | Management | `Dashboards.Management.Read` | Management dashboard |
| E181 | GET | `/api/v1/dashboards/finance` | Finance | `Dashboards.Finance.Read` | Finance dashboard |
| E182 | GET | `/api/v1/dashboards/manager` | Manager | `Dashboards.Manager.Read` | Manager dashboard |
| E183 | GET | `/api/v1/dashboards/employee` | Employee (own) | `Dashboards.Employee.Read` | Employee dashboard |
| **Notifications** | | | | | |
| E184 | GET | `/api/v1/notifications` | Any (own) | — | Notification history |
| E185 | GET | `/api/v1/notifications/{id}` | Any (own) | — | Get notification |
| E186 | POST | `/api/v1/notifications/{id}/read` | Any (own) | — | Mark read |
| E187 | POST | `/api/v1/notifications/read-all` | Any (own) | — | Mark all read |
| E188 | GET | `/api/v1/notifications/unread-count` | Any (own) | — | Unread count |
| **Audit** | | | | | |
| E189 | GET | `/api/v1/audit-logs` | Admin/Finance/Management (TBD) | `Audit.Read` | Search audit records |
| E190 | GET | `/api/v1/audit-logs/{id}` | Admin/Finance/Management (TBD) | `Audit.Read` | Audit record detail |
| **Background Jobs** | | | | | |
| E191 | GET | `/api/v1/jobs` | Any (own jobs) | `Jobs.Read` | List jobs |
| E192 | GET | `/api/v1/jobs/{id}` | Any (own jobs) | `Jobs.Read` | Job status |
| E193 | GET | `/api/v1/jobs/{id}/result` | Any (own jobs) | `Jobs.Read` | Job result |
| E194 | POST | `/api/v1/jobs/{id}/cancel` | Requester (semantics TBD) | `Jobs.Cancel` | Cancel job |
| **AI** | | | | | |
| E195 | POST | `/api/v1/ai/financial-analysis` | Management, Finance | `Ai.FinancialAnalysis.Request` | Request financial analysis |
| E196 | POST | `/api/v1/ai/anomaly-detection` | Finance, Management | `Ai.AnomalyDetection.Request` | Request anomaly detection |
| E197 | POST | `/api/v1/ai/cash-flow-forecast` | Management, Finance | `Ai.CashFlowForecast.Request` | Request cash-flow forecast |
| E198 | POST | `/api/v1/ai/report-summary` | Management (Finance TBD) | `Ai.ReportSummary.Request` | Request report summary |
| E199 | GET | `/api/v1/ai/jobs` | Management, Finance (own) | `Ai.Read` | List AI requests |
| E200 | GET | `/api/v1/ai/jobs/{id}` | Management, Finance (own) | `Ai.Read` | AI job status |
| E201 | GET | `/api/v1/ai/jobs/{id}/result` | Management, Finance (own) | `Ai.Read` | AI result |
| **Health & System (Technical / Infrastructure)** | | | | | |
| E202 | GET | `/health` | Admin / infra network | `System.Health.Read` | Aggregate health |
| E203 | GET | `/health/live` | Anonymous (minimal) | — | Liveness |
| E204 | GET | `/health/ready` | Anonymous (minimal) | — | Readiness |
| E205 | GET | `/openapi/v1.json` | Development only | — | OpenAPI description |
| **Additional implemented API routes (not in the original SRS endpoint list)** | | | | | |
| E206 | PUT | `/api/v1/users/{id}` | Authorized | `Identity.Users.Update` | Update user |
| E207 | GET | `/api/v1/departments/hierarchy` | Authorized | `Organization.Departments.Read` | Department hierarchy |
| E208 | GET | `/api/v1/leads/all` | Authorized | `CRM.Leads.Read` | List leads without pagination |

**Total: 208 HTTP routes (E001–E208), including 3 implementation routes added beyond the original API scope.** SignalR hub `/hubs/notifications` is documented in §26 and is not counted above.

---

## 34. API Open Decisions

### Confirmed (decided by the SRS and applied)

| Decision | Basis |
| --- | --- |
| RESTful HTTP/JSON with explicit action endpoints for business operations | SRS-API-001 |
| DTO-based contracts; no entity leakage | SRS-API-002 |
| Bearer access token on all endpoints except sign-in/refresh | SRS-API-006 |
| Short-lived access token plus refresh token | SRS-AUTH-002 |
| Rotating single-use refresh tokens | SRS-AUTH-004 (the SRS marks it Recommendation) |
| Idempotency key for CreateInvoice, RecordPayment, PostJournalEntry, reversal | SRS-API-009 |
| Version/concurrency tokens for invoices, tasks, contracts; stale → 409 | SRS-API-010 |
| One uniform error structure; 400/401/403/404/409/422/500/502/503 | SRS-ERR-001, §24 |
| Paginated lists with total count; whitelisted filter/sort fields | SRS-API-004/005 |
| ISO UTC dates; exact decimal money; stable string enums | SRS-API-011 |
| One authenticated real-time connection endpoint | SRS-API-012 |
| Accounting is the single source of financial truth for reports, dashboards, and AI figures | SRS-ACC-001 |
| AI is read-only and advisory; facts and commentary are separated | SRS-AI-003/009 |
| Audit is append-only from the application perspective | SRS-AUD-005 |
| Financial operations are atomic; notification and AI failures never roll them back | SRS-INT-001/007 |
| Chat is not implemented in this release | SRS-RT-014 |

### Recommended (API-design decisions made here, not approved business requirements)

| Recommendation | Where |
| --- | --- |
| URL versioning `/api/v1/` | §3 |
| Success/collection envelope `{data, message, pagination, correlationId}` | §6 |
| Pagination default 20, maximum 100; `sortDirection` default `asc` | §8 |
| `Idempotency-Key` header as the canonical key location; key reuse with a different payload → 409 | §9 |
| `camelCase` JSON; unknown or backend-controlled fields rejected with 400 | §5 |
| All permission names (`Resource.Action`) | §33 |
| `details[].code` machine-readable reasons | §6 |
| `429` + `Retry-After` for rate limiting | §7, §31 |
| Activate/reactivate endpoints for users, departments, employees, services, expense categories | §12, §13, §15, §21 |
| Role creation/update endpoints | E015, E017 |
| `GET /auth/me`, `POST /auth/change-password` | E004, E005 |
| `GET /opportunities/{id}/client-matches` | E049 |
| `POST /invoices/calculate` preview; invoice-level `taxAmount` and `discountAmount` | E120, §19 |
| Contract history view; contracted-service cancel | E076, E082 |
| Task status history; document metadata update; document associations | E098, E104, E107, E108 |
| `GET /payments` cross-invoice list; `GET /invoices/{id}/journal-entries`; `GET /journal-entries/{id}/validate`, `/source` | E132, E129, E157, E164 |
| Reconciliation endpoint | E169 |
| Async report generation endpoint | E179 |
| Draft journal entries may be saved unbalanced; balance enforced at post | E153, E158 |
| Job cancellation endpoint | E194 |
| Unified `/jobs` plus typed `/ai/jobs` views; async `202` for all AI submissions | §28, §29 |
| Hub path `/hubs/notifications`; `access_token` query string for hub auth; notification type codes; `TaskStatusUpdated`, `DashboardRefreshRequested` messages | §26 |
| At-most-once push plus guaranteed retrieval via persistence | §26 (SRS-RT-008) |
| Health endpoints and OpenAPI endpoint exposure | §30 |
| `GET /...` of out-of-scope resources may return 404 | SRS-AUTHZ-008 |

### TBD (unresolved — not silently decided)

| # | TBD — Requires Architectural/Product Decision (unless noted) | Related |
| -: | --- | --- |
| 1 | Pagination default and maximum sizes (**Performance/API Decision**) | SRS-API-004 |
| 2 | Exact permission catalog and role/permission matrix | SRS-TBD-03 |
| 3 | Data scope per role (ownership vs department vs team) | SRS-TBD-04 |
| 4 | Multi-role per user; Admin visibility of business data | OQ-14 |
| 5 | Token lifetimes; access-token revocation approach | SRS-TBD-01 |
| 6 | Password policy, reset mechanism, forced change on first login, account unlock | SRS-TBD-02 |
| 7 | Long-term API versioning mechanism | SRS-API-008 |
| 8 | Concurrency mechanism (ETag/If-Match vs RowVersion/version field) | SRS-TBD-11 |
| 9 | Idempotency key retention window | SRS-API-009 |
| 10 | File storage provider; allowed file types and sizes; malware scanning; document versioning; retention | SRS-TBD-05, SRS-DOC-004/005 |
| 11 | Rate limit thresholds, CORS origins, security header values | SRS-NFR-002, SRS-API-014 |
| 12 | Report export formats | SRS §16 |
| 13 | Thresholds between sync and async report generation; performance and SLA targets (**Performance/SLA Decision**) | SRS-NFR-003 |
| 14 | Accounts Payable scope and data model | OQ-15 |
| 15 | Aging bucket boundaries; cash-flow method | SRS §16 |
| 16 | Dashboard caching rules; default dashboard period | SRS §17 |
| 17 | AI data-sharing policy; analysis-type catalog | OQ-07; provider/model decision resolved to Google Gemini `gemini-3.8-flash` |
| 18 | Anomaly detection approach; forecast horizon values | OQ-08, OQ-09 |
| 19 | AI validation failure handling (reject vs flag); persistence of AI results | SRS-AI-004, SRS-AI-010 |
| 20 | Reviewable false-positive action for anomalies | SRS-FR-072 |
| 21 | Background job framework, retry counts, result retention, cancellation semantics | SRS-TBD-12, SRS-BG-003/005/007 |
| 22 | Real-time backplane for multi-instance deployments; recipients not specified for events | SRS-TBD-13, SRS-RT-005/011 |
| 23 | Notification preferences | OQ-04 |
| 24 | Audit reviewer roles, retention, framework | SRS-TBD-16, OQ-17 |
| 25 | Approval workflows (contracts, expenses, timesheets, invoices) | SRS-TBD-15, OQ-02 |
| 26 | Billing basis per contracted service; billing trigger | OQ-12 |
| 27 | Overpayment policy; payment method list | SRS-TBD-07 |
| 28 | Accounting recognition points and account mapping | SRS-TBD-08, OQ-11 |
| 29 | Posted-entry immutability and reversal policy (BRP-01) | SRS-TBD-09, OQ-10 |
| 30 | Fiscal periods and closing | SRS-TBD-10, OQ-19 |
| 31 | Currency, tax model, rounding policy; money wire format | SRS-TBD-17, OQ-16 |
| 32 | Invoice credit model; whether Draft invoices can be discarded; cancellation when payments exist | SRS-FR-041 |
| 33 | Invoice, entry, and contract numbering formats | SRS-INV-010, SRS-JE-008 |
| 34 | Lead reopen; client duplicate attributes; one open opportunity per lead | SRS §7, SRS-CRM-005 |
| 35 | Who creates assignments; assignment grouping of services; progress calculation; deadline warning thresholds | OQ-13, SRS-OPS-001/005/007 |
| 36 | Timesheet applicability, maximum hours per day, approval workflow | OQ-03, BRP-09 |
| 37 | Localization and display timezone | SRS-TBD-18 |
| 38 | Department hierarchy depth; employee reporting-line modelling | SRS-ORG-003/007 |
| 39 | OpenAPI document path and exposure | SRS-API-013 |

---

## 35. SRS-to-Specification Coverage Check

This section checks whether requirements are represented in this document. **PASS means specified, not implemented or runtime-verified.** See §36 for the code snapshot.

| Area | Required by SRS | Endpoints Defined | Status |
| --- | --: | --: | --- |
| Authentication | Yes | 5 | PASS (password reset TBD) |
| Authorization (users, roles, permissions) | Yes | 15 | PASS (permission matrix TBD) |
| Organization | Yes | 13 | PASS |
| CRM | Yes | 27 | PASS |
| Contracts | Yes | 22 | PASS (approval TBD) |
| Operations (assignments, tasks, workload) | Yes | 18 | PASS |
| Documents | Yes | 8 | PASS (storage TBD) |
| Timesheets | Yes | 7 | PASS/TBD (approval workflow TBD) |
| Invoices | Yes | 14 | PASS (credit/tax model TBD) |
| Payments | Yes | 5 | PASS |
| Expenses | Yes | 11 | PASS (approval TBD) |
| Accounting | Yes | 24 | PASS (BRP-01 reversal TBD) |
| Reports | Yes | 10 | PASS/TBD (A/P and export TBD) |
| Dashboards | Yes | 4 | PASS |
| Notifications | Yes | 5 | PASS (preferences TBD) |
| SignalR | Yes | 0 HTTP (1 hub, §26) | PASS |
| Audit | Yes | 2 | PASS (reviewer roles TBD) |
| Background Jobs | Yes | 4 | PASS/TBD (cancellation TBD) |
| AI | Yes | 7 | PASS |
| Health | Technical | 4 | PASS |

**Self-audit statement**

- **Total HTTP routes in this document:** 208 (E001–E208), matching the inventory in §33 row for row.
- **Total SignalR hubs:** 1 (`/hubs/notifications`).
- **Total endpoint groups/modules:** 19 REST groups plus 1 SignalR hub.
- **Of the original 205 planned endpoints,** 4 are Technical / Infrastructure endpoints (E202–E205), and 5 are marked TBD or conditional (E041 lead reopen, E114–E115 timesheet review workflow, E159 journal reversal, E174 accounts payable). E174 has no detailed contract and is deferred pending the vendor/invoice model decision.
- **SRS capabilities intentionally marked N/A (no HTTP endpoint):** authorization enforcement and data-scope enforcement (SRS-FR-007/008), overdue detection (SRS-FR-044), business event handling (SRS-FR-080), audit recording (SRS-FR-081), internal chat (SRS-FR-085), and the internal behaviours listed in §32 (atomicity, domain validation, retry, AI internal validation, audit internals).
- **SRS capabilities with no endpoint because they are TBD:** notification preferences (SRS-FR-079), document versioning (SRS-DOC-005), fiscal periods (SRS-ACC-008), password reset (SRS-AUTH-006), report export, approval workflows, and anomaly false-positive review.
- **Capabilities served through SignalR rather than REST:** real-time notification delivery (SRS-FR-077) and dashboard live refresh (SRS-FR-084).
- **SignalR notification delivery:** persisted notifications are published as `NotificationReceived` to a server-derived per-user group; reconnecting clients can recover missed events through E184. Delivery is best-effort after persistence (no Outbox/retry guarantee).
- **Unresolved API decisions:** 39 items are tracked in §34. The Gemini provider/model choice is now resolved explicitly; data-sharing policy and other listed decisions remain open.
- **Core guarantees verified in this specification:**
  - Every SRS-FR-001..085 requirement maps to an endpoint, a SignalR element, a TBD marker, or an explicit N/A (§32.1).
  - Business actions use explicit action endpoints.
  - Financial commands specify idempotency and concurrency (§9, §10).
  - Backend-controlled financial values are never client-writable.
  - AI endpoints are read-only.
  - Audit is append-only.


## 36. Implementation Status Snapshot (2026-12-09)

This is a static comparison of the checked-in API routes and middleware against this specification. It does not claim successful runtime or database integration testing. “Implemented” means a matching route or infrastructure mapping is present in the current source.

### Implemented API surface

- The application currently exposes **207 unique HTTP method/path routes**. E012 and E019 now reflect the actual routes and methods. Three additional implemented routes have been added to the inventory as E206–E208; E013, E033, E100, E179, and E195–E201 are also implemented.
- E012 replaces the user's role set using `PUT /api/v1/users/{id}/roles` and `AssignRolesRequestDto.Roles`; it is guarded by the `Identity.Users.Update` policy. The older single-role body and `Users.AssignRole` permission name were inaccurate.
- E019 is `GET /api/v1/permissions/by-role/{roleId}`, guarded by `Identity.Permissions.Read`.
- E100 returns completed/on-time/overdue task metrics and approved timesheet hours, scoped to employees assigned to the caller manager's assignments.
- E179 persists a report-generation job and a hosted worker executes the six defined report types. The worker rechecks the requester's account and report permission before execution.
- E195–E201 expose Gemini-backed financial analysis, expense anomaly review, cash-flow forecast, report summaries, and caller-scoped AI job/result reads. Jobs are audited and processed by the hosted worker; the configured Gemini key is read from application configuration. The project owner reports a successful live Gemini request.
- Gemini calls require `Gemini__ApiKey` to be present in the API process environment or configured secret store. The missing key prevents submissions but does not prevent the API from starting.
- AI provider payloads minimize direct identifiers: expense rows use opaque per-request references and omit category/contract identifiers; report summaries remove identifier/contact/name-like fields; free-text analysis inputs redact detected email, phone, and GUID patterns. This is partial technical minimization, not a substitute for an approved financial-data sharing policy; names or sensitive details written in free text may not be detected.
- E202–E204 are mapped: aggregate health requires `System.Health.Read`; liveness and readiness allow anonymous access. Only the database check is currently registered. E205 is served from `/openapi/v1.json` in Development; it is not exposed by the current Swagger middleware outside Development.
- E013 is implemented with an `Identity.Users.Update` policy, audit, refresh-token revocation, and safeguards against removing the sole role or the last active Admin. The current role-replacement flow enforces a single-role invariant, so ordinary users cannot reach a successful role removal unless the role model is intentionally changed to support multi-role assignments.
- E033 is implemented as a paginated endpoint. HR can inspect employees company-wide; managers can inspect direct reports only. Both employee-read and task-read permissions are required.

### Specified routes or capabilities not implemented

- **E174** Accounts Payable remains deferred pending the vendor/invoice model and its business rules.
- **Background-job execution:** E179 and AI E195–E201 create and execute report/AI jobs through a hosted worker. Other queued job types remain outside the implemented route set.

### Cross-cutting implementation gaps

The API applies configurable per-IP fixed-window rate limits to controller and hub endpoints (stricter policy on login/refresh), and a correlation-ID middleware generates/returns `X-Correlation-Id` as a response header. The current API does not use the standard response envelope, so it does not yet add the correlation id to every JSON response body as §5 describes. CORS configuration, a centralized exception handler, an Outbox, and an overdue-work background scanner are still absent. These are separate implementation requirements from merely documenting their behavior in §§31–32. Health endpoint exposure also needs an explicit architecture decision because anonymous liveness/readiness differs from the broad bearer-token rule in SRS-API-006.

### Route reconciliation

The original E001–E205 list had two path/method mismatches (E012 and E019) and omitted three implemented routes (E206–E208). With those corrected, the current static route inventory has **one specified route not present in the code snapshot**: E174. E174 is intentionally deferred by the product decision recorded above. This count does not include the SignalR hub or non-route cross-cutting requirements.
