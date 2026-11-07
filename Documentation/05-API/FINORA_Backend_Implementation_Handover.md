# FINORA ERP -- Backend Implementation & API Handover

> **Purpose:** This document explains the backend work covered in the
> current implementation, how the modules fit together, the available
> API endpoints, authorization expectations, and how the team can test
> the APIs before merging or publishing changes.
>
> **Important status note:** The endpoint list and implementation notes
> below reflect the work discussed for this branch. A listed endpoint
> should be considered *implemented* only if it exists in the current
> controller and builds successfully. A test scenario is a *test plan*,
> not proof that the test has already passed. Record actual Postman
> results before marking an endpoint complete.

------------------------------------------------------------------------

## 1. Project Overview

FINORA is an ERP backend built with **ASP.NET Core Web API**, **.NET
10**, **Entity Framework Core**, **SQL Server**, and a layered
architecture.

The solution is organized into these projects:

  -----------------------------------------------------------------------
  Project                             Responsibility
  ----------------------------------- -----------------------------------
  `ERP.Domain`                        Core business entities, enums, and
                                      domain-level abstractions. It
                                      should not depend on ASP.NET
                                      Identity or Infrastructure.

  `ERP.Application`                   DTOs, service interfaces,
                                      repository interfaces, application
                                      services, result models, and
                                      use-case/business orchestration.

  `ERP.Infrastructure`                EF Core `DbContext`, entity
                                      configurations, repositories,
                                      ASP.NET Identity implementation,
                                      JWT services, and database seeding.

  `ERP.API`                           HTTP controllers, dependency
                                      injection composition,
                                      authentication/authorization
                                      configuration, and middleware
                                      pipeline.

  `ERP.UnitTests`                     Automated unit tests for
                                      application behavior.
  -----------------------------------------------------------------------

### Request flow

The intended request flow is:

``` text
HTTP Request
    |
    v
ERP.API Controller
    |
    v
Application Service / Use Case
    |
    +------> Repository Interface
    |              |
    |              v
    |       Infrastructure Repository
    |              |
    |              v
    |          EF Core / SQL Server
    |
    v
Result / DTO
    |
    v
HTTP Response
```

For Identity operations, the Infrastructure services use ASP.NET Core
Identity managers such as `UserManager<ApplicationUser>` and
`RoleManager<ApplicationRole>`.

------------------------------------------------------------------------

## 2. Technology and Environment

-   Framework: **.NET 10**
-   SDK used during development: **10.0.401**
-   ORM: **Entity Framework Core 10**
-   Database: **SQL Server**
-   Authentication: **JWT Bearer**
-   User and role management: **ASP.NET Core Identity**
-   API testing: **Postman**

The development connection string discussed for the local SQL Server
instance is:

``` text
Server=.;Database=FINORADB;Trusted_Connection=True;TrustServerCertificate=True;
```

Do not commit real production credentials, private keys, signing
secrets, or environment-specific connection strings. Use user secrets or
environment variables for sensitive configuration.

------------------------------------------------------------------------

## 3. Authentication and Identity

### 3.1 Identity model

The Identity implementation is kept in `ERP.Infrastructure`, rather than
introducing ASP.NET Identity dependencies into the Domain layer.

The main Identity types include:

-   `ApplicationUser` -- extends `IdentityUser<Guid>`.
-   `ApplicationRole` -- extends `IdentityRole<Guid>`.
-   `Permission` -- represents an application permission.
-   `RolePermission` -- joins roles and permissions.
-   `RefreshToken` -- stores refresh-token data.

`FinoraDbContext` derives from:

``` csharp
IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
```

`ApplicationUser` also contains application-specific fields, including:

-   `EmployeeId` -- nullable link to an Employee.
-   `Status` -- application account status (`Active`, `Inactive`, or
    `Locked`).
-   `LastLoginAt`
-   `CreatedAt`
-   `ModifiedAt`
-   Soft-delete fields.

The relationship between `ApplicationUser` and `Employee` is configured
with a nullable foreign key and restrictive delete behavior. This allows
a user account to exist without an employee link, while preventing
accidental deletion of an employee that is referenced by a user.

### 3.2 Authentication features

The authentication API covers:

1.  Login.
2.  Refresh-token flow.
3.  Logout / refresh-token revocation.
4.  Current-user information (`me`).
5.  Change password.

JWT authentication is configured in the API. The middleware order must
be:

``` csharp
app.UseAuthentication();
app.UseAuthorization();
```

Authentication must run before authorization so that the request user
and claims are available when policies are evaluated.

### 3.3 Development seed account

The development seeding configuration discussed for this project creates
an Admin account:

``` text
Email:    admin@finora.local
Password: Admin@12345
Role:     Admin
```

**Development only:** Do not use this account or password in production.
Replace development credentials and secrets before deployment.

### 3.4 Authentication test request

Login:

``` http
POST /api/v1/auth/login
Content-Type: application/json
```

Example body:

``` json
{
  "email": "admin@finora.local",
  "password": "Admin@12345"
}
```

Copy the returned access token and use it in Postman:

``` text
Authorization: Bearer <access-token>
```

The exact request body for refresh, logout, and change-password must
match the corresponding request DTOs in the current source code. Do not
assume field names from this document if the DTO differs.

------------------------------------------------------------------------

## 4. Roles, Permissions, and Authorization

### 4.1 Role-based and permission-based access

The system supports roles and granular permissions:

-   Users can be assigned one or more roles.
-   Roles can be assigned permissions.
-   Controllers/endpoints are protected by authorization policies.
-   A policy checks whether the authenticated user has the permission
    required by the endpoint.

This is more granular than checking only whether a user belongs to a
role.

### 4.2 Authorization components

The implementation discussed includes:

-   `IPermissionChecker` in the Application abstractions.
-   A permission-checking implementation in Infrastructure.
-   Permission catalog and role-permission data.
-   Authorization policies configured in the API.
-   `[Authorize]` and `[Authorize(Policy = "...")]` attributes on
    controllers/actions.

Example:

``` csharp
[Authorize]
[Authorize(Policy = "Organization.Departments.Read")]
```

The class-level `[Authorize]` requires an authenticated user. The
action-level policy additionally requires the configured permission.

### 4.3 Three checks required for every new permission

For a new endpoint policy to work, verify all three:

1.  The permission code exists in the permission catalog / seeded data.
2.  The matching policy is registered in API authorization
    configuration.
3.  The permission is assigned to the role of the user being tested.

Having an `[Authorize(Policy = "...")]` attribute alone does not create
the permission or assign it to a role.

### 4.4 Expected authorization responses

  -----------------------------------------------------------------------
  Situation                           Expected result
  ----------------------------------- -----------------------------------
  No access token on a protected      `401 Unauthorized`
  endpoint                            

  Valid token, but missing required   `403 Forbidden`
  permission                          

  Valid token with required           Request reaches the action;
  permission                          response depends on the operation
  -----------------------------------------------------------------------

A useful authorization test is to sign in as a user who has
`Identity.Users.Read` but does not have `Identity.Roles.Read`, then call
`GET /api/v1/roles`. The expected result is `403 Forbidden`.

------------------------------------------------------------------------

## 5. User Management API

Base route:

``` text
/api/v1/users
```

The Users API discussed includes these operations:

  -----------------------------------------------------------------------------------------
                     \# Method           Route                             Purpose
  --------------------- ---------------- --------------------------------- ----------------
                      1 GET              `/api/v1/users`                   List users with
                                                                           pagination and
                                                                           filters

                      2 GET              `/api/v1/users/{id}`              Get a user by ID

                      3 POST             `/api/v1/users`                   Create a user

                      4 PUT              `/api/v1/users/{id}`              Update user
                                                                           information

                      5 POST             `/api/v1/users/{id}/deactivate`   Deactivate a
                                                                           user

                      6 POST             `/api/v1/users/{id}/activate`     Activate a user

                      7 PUT              `/api/v1/users/{id}/roles`        Replace a user's
                                                                           role assignments

                      8 GET              `/api/v1/users/{id}/roles`        Get a user's
                                                                           roles
  -----------------------------------------------------------------------------------------

### 5.1 User listing

The service supports pagination and filtering. The discussed
implementation includes:

-   Search by email, username, or employee full name.
-   Filter by account status.
-   Filter by role.
-   Stable ordering before pagination.
-   Exclusion of soft-deleted users.
-   Employee navigation loading for employee-name mapping.

### 5.2 User--Employee relationship safeguards

When creating or changing a user's employee link, the service validates
that:

-   The employee exists.
-   The employee is not soft-deleted.
-   The employee is active.
-   The employee is not already linked to another non-deleted user.

The employee link is optional (`EmployeeId` can be null).

### 5.3 Account and role safeguards

The discussed service includes protections such as:

-   Preventing duplicate email creation through Identity.
-   Validating requested roles before assigning them.
-   Preventing deactivation of the last active Admin.
-   Preventing removal of the Admin role from the last active Admin.
-   Validating user status against the supported values.

Role assignment is intended to replace the user's current role list with
the requested role list, not append roles silently.

### 5.4 Example create-user request

Use only if the current `CreateUserRequestDto` has these fields:

``` http
POST /api/v1/users
```

``` json
{
  "email": "testuser@finora.local",
  "password": "Test@12345",
  "employeeId": null,
  "roles": [
    "HRManagerUpdated"
  ]
}
```

Example role assignment:

``` http
PUT /api/v1/users/{id}/roles
```

``` json
{
  "roles": [
    "HRManagerUpdated"
  ]
}
```

The role name must exist in the database. Use the actual role names
returned by `GET /api/v1/roles`.

------------------------------------------------------------------------

## 6. Roles API

Base route:

``` text
/api/v1/roles
```

The Roles API discussed includes:

  ------------------------------------------------------------------------------------------
                     \# Method           Route                              Purpose
  --------------------- ---------------- ---------------------------------- ----------------
                      1 GET              `/api/v1/roles`                    List roles

                      2 GET              `/api/v1/roles/{id}`               Get role by ID

                      3 POST             `/api/v1/roles`                    Create role

                      4 PUT              `/api/v1/roles/{id}`               Update role

                      5 PUT              `/api/v1/roles/{id}/permissions`   Replace
                                                                            permissions
                                                                            assigned to a
                                                                            role
  ------------------------------------------------------------------------------------------

Example create-role request (confirm the current DTO fields):

``` http
POST /api/v1/roles
```

``` json
{
  "name": "HRTester",
  "description": "HR testing role"
}
```

Example role-permission assignment:

``` http
PUT /api/v1/roles/{id}/permissions
```

``` json
{
  "permissionCodes": [
    "Identity.Users.Read",
    "Identity.Users.Create",
    "Identity.Users.Update"
  ]
}
```

Permission codes must match existing catalog entries exactly.

------------------------------------------------------------------------

## 7. Permissions API

Base route:

``` text
/api/v1/permissions
```

  ------------------------------------------------------------------------------------------------
                     \# Method           Route                                    Purpose
  --------------------- ---------------- ---------------------------------------- ----------------
                      1 GET              `/api/v1/permissions`                    List
                                                                                  permissions;
                                                                                  optionally
                                                                                  filter by module

                      2 GET              `/api/v1/permissions/by-role/{roleId}`   List permissions
                                                                                  assigned to a
                                                                                  role
  ------------------------------------------------------------------------------------------------

Example module filter:

``` http
GET /api/v1/permissions?module=Identity
```

The permission catalog service should order/filter using entity
properties before projecting to DTOs, so EF Core can translate the query
correctly.

------------------------------------------------------------------------

## 8. Organization -- Departments

Base route:

``` text
/api/v1/departments
```

The Departments controller source shared during implementation contains
the following five actions. Activate and Deactivate service methods are
also present in the shared `IDepartmentService` / `DepartmentService`
code; the controller must expose them before counting them as HTTP
endpoints.

  ---------------------------------------------------------------------------------------------------
                 \# Method        Route                                   Purpose       Controller
                                                                                        status in
                                                                                        shared code
  ----------------- ------------- --------------------------------------- ------------- -------------
                  1 GET           `/api/v1/departments`                   Paginated     Present
                                                                          list and      
                                                                          filters       

                  2 GET           `/api/v1/departments/hierarchy`         Department    Present
                                                                          tree          

                  3 GET           `/api/v1/departments/{id}`              Get           Present
                                                                          department by 
                                                                          ID            

                  4 POST          `/api/v1/departments`                   Create        Present
                                                                          department    

                  5 PUT           `/api/v1/departments/{id}`              Update        Present
                                                                          department    

                  6 POST          `/api/v1/departments/{id}/deactivate`   Deactivate    Add/verify in
                                                                          department    controller

                  7 POST          `/api/v1/departments/{id}/activate`     Activate      Add/verify in
                                                                          department    controller
  ---------------------------------------------------------------------------------------------------

### 8.1 Department entity

The Department model discussed includes:

-   `Code`
-   `Name`
-   `Description`
-   `ParentDepartmentId` (nullable)
-   `ParentDepartment`
-   `SubDepartments`
-   `Employees`
-   `IsActive`
-   Audit fields inherited from the auditable base entity.

`IsActive` was added as a non-nullable boolean with a default value of
`true`.

### 8.2 Department relationships

A department can have an optional parent department and multiple
sub-departments. Employees belong to a department through a required
`DepartmentId` relationship.

The relationship uses restrictive delete behavior to avoid deleting a
department while dependent records still reference it.

### 8.3 Department hierarchy

`GET /api/v1/departments/hierarchy` returns a tree-shaped DTO
(`DepartmentTreeDto`) with a `Children` collection. This is different
from a flat paginated list.

### 8.4 Example create-department request

Confirm field names against `CreateDepartmentRequestDto`:

``` http
POST /api/v1/departments
```

``` json
{
  "code": "IT",
  "name": "Information Technology",
  "description": "IT Department",
  "parentDepartmentId": null
}
```

Example child department:

``` json
{
  "code": "DEV",
  "name": "Development",
  "description": "Development Department",
  "parentDepartmentId": "<IT-DEPARTMENT-ID>"
}
```

### 8.5 Department validation scenarios

Test at least:

-   Duplicate department code.
-   Missing required code or name.
-   Parent department ID that does not exist.
-   Parent department that is inactive.
-   Department set as its own parent.
-   Attempt to deactivate a department that has active employees.
-   Hierarchy response contains child departments under the correct
    parent.

**Implementation review items:** The shared DepartmentService code
should be reviewed to ensure it uses tracked entities for updates,
checks parent activity, prevents indirect parent cycles, and uses
`HasActiveEmployeesAsync` before deactivation. Also verify that list/get
operations load or project the parent name if `DepartmentDto` includes
`ParentDepartmentName`.

------------------------------------------------------------------------

## 9. Organization -- Employees

Base route:

``` text
/api/v1/employees
```

The Employees API discussed includes:

    \# Method   Route                                 Purpose
  ---- -------- ------------------------------------- ---------------------
     1 GET      `/api/v1/employees`                   List employees
     2 GET      `/api/v1/employees/{id}`              Get employee by ID
     3 POST     `/api/v1/employees`                   Create employee
     4 PUT      `/api/v1/employees/{id}`              Update employee
     5 POST     `/api/v1/employees/{id}/deactivate`   Deactivate employee
     6 POST     `/api/v1/employees/{id}/activate`     Activate employee

### 9.1 Employee entity

The Employee model discussed includes:

-   `EmployeeNumber`
-   `FirstName`
-   `LastName`
-   `Email`
-   `PhoneNumber`
-   `JobTitle`
-   `HireDate` (`DateOnly`)
-   `IsActive`
-   Soft-delete fields (`IsDeleted`, `DeletedAt`, `DeletedBy`)
-   Required `DepartmentId` and `Department`
-   Optional `ManagerId` and `Manager`
-   `DirectReports`
-   Related operational collections such as assigned tasks and
    timesheets.

### 9.2 Employee validation scenarios

Test at least:

-   Duplicate EmployeeNumber.
-   Duplicate email.
-   Missing or invalid department.
-   Inactive department.
-   Missing or inactive manager.
-   Employee assigned as their own manager.
-   Manager hierarchy cycle (for example, A manages B, then attempt to
    make B manage A).
-   Correct department and manager names in returned DTOs.
-   Employee activate/deactivate behavior.
-   Soft-deleted employees are excluded from normal queries.

### 9.3 Example create-employee request

Confirm field names against `CreateEmployeeRequestDto`:

``` http
POST /api/v1/employees
```

``` json
{
  "employeeNumber": "EMP-001",
  "firstName": "Ahmed",
  "lastName": "Mohamed",
  "email": "ahmed@finora.local",
  "phoneNumber": "01012345678",
  "jobTitle": "Software Engineer",
  "hireDate": "2026-11-01",
  "departmentId": "<IT-DEPARTMENT-ID>",
  "managerId": null
}
```

Example employee with a manager:

``` json
{
  "employeeNumber": "EMP-002",
  "firstName": "Sara",
  "lastName": "Ali",
  "email": "sara@finora.local",
  "phoneNumber": "01098765432",
  "jobTitle": "Junior Developer",
  "hireDate": "2026-11-02",
  "departmentId": "<IT-DEPARTMENT-ID>",
  "managerId": "<EMP-001-ID>"
}
```

For updates, if the request DTO supports `ClearManager`, use it to
explicitly clear a manager relationship. A nullable `ManagerId` alone
may mean "no change" rather than "clear the manager," depending on the
service implementation.

------------------------------------------------------------------------

## 10. Database and Migrations

The database context is `FinoraDbContext`.

The migrations discussed during development include:

-   `InitialCreate`
-   `SeedingData`
-   `AddOpportunityServiceInterests`
-   `AddClientOriginOpportunity`
-   `AddClientOwnerId`
-   `AddTaskStatusHistory`
-   `AddDocumentCategory`
-   `AddIdentityAuth`
-   `AddDepartmentIsActive`

The `AddDepartmentIsActive` migration adds a non-nullable SQL Server
`bit` column named `IsActive` to `Departments`, with
`defaultValue: true`. Existing department rows therefore receive `true`
for the new column.

Migration source:

``` csharp
migrationBuilder.AddColumn<bool>(
    name: "IsActive",
    table: "Departments",
    type: "bit",
    nullable: false,
    defaultValue: true);
```

To apply migrations in the development environment, from the solution
directory:

``` powershell
dotnet ef database update --project src/ERP.Infrastructure --startup-project src/ERP.API
```

Before applying a migration to a shared or production database, confirm
the target connection string and take the required backup.

------------------------------------------------------------------------

## 11. Postman Setup

### 11.1 Environment variables

Create a Postman environment with:

  Variable            Example
  ------------------- -----------------------------------------
  `baseUrl`           `https://localhost:7220`
  `accessToken`       Set after login
  `refreshToken`      Set after login
  `departmentId`      Set after creating a department
  `subDepartmentId`   Set after creating a child department
  `employeeId`        Set after creating an employee
  `managerId`         Set after creating the manager employee
  `userId`            Set after creating a user
  `roleId`            Set after creating a role

Use this URL style:

``` text
{{baseUrl}}/api/v1/departments
```

Set Authorization to **Bearer Token** and use `{{accessToken}}` for
protected requests.

### 11.2 Recommended test order

Run tests in this order because later requests depend on IDs created
earlier:

1.  Login as Admin.
2.  Confirm the token works with a protected GET request.
3.  Create a parent Department.
4.  Create a child Department using the parent ID.
5.  Test department list, details, filters, and hierarchy.
6.  Create a manager Employee in an active Department.
7.  Create another Employee and assign the manager ID.
8.  Test employee list, details, filters, and updates.
9.  Test employee deactivate and activate.
10. Test department deactivate and activate, including the
    active-employee restriction.
11. Create a test Role.
12. Assign selected permissions to the Role.
13. Create a test User and assign the Role.
14. Sign in as the test User and verify allowed and forbidden endpoints.
15. Test invalid IDs, duplicate values, missing fields, and invalid
    relationships.
16. Test refresh and logout behavior.
17. Run the build and automated tests.

Use separate test records or reset the local test data when repeating
tests. Some tests deliberately change state (for example, deactivate,
logout, or change password).

------------------------------------------------------------------------

## 12. Success and Failure Test Matrix

For every endpoint, record at least one successful scenario and one
failure scenario.

  -------------------------------------------------------------------------
  Module                  Success scenarios       Failure scenarios
  ----------------------- ----------------------- -------------------------
  Authentication          Valid login, valid      Wrong credentials,
                          refresh, current-user   invalid/expired/revoked
                          retrieval, successful   refresh token, invalid
                          password change         current password

  Users                   Create, retrieve,       Duplicate email, unknown
                          update,                 role, invalid status,
                          activate/deactivate,    unknown user ID, attempt
                          assign roles            to deactivate last active
                                                  Admin

  Roles                   Create, retrieve,       Duplicate role name,
                          update, assign          unknown role ID, unknown
                          permissions             permission code

  Permissions             List all, filter by     Missing permission /
                          module, list            unauthorized caller,
                          permissions by role     unknown role ID

  Departments             Create parent/child,    Duplicate code, missing
                          retrieve, list,         fields, unknown/inactive
                          hierarchy, update,      parent, self-parent,
                          activate/deactivate     invalid hierarchy, active
                                                  employees blocking
                                                  deactivation

  Employees               Create, retrieve, list, Duplicate employee
                          update,                 number/email,
                          activate/deactivate,    unknown/inactive
                          assign manager          department,
                                                  unknown/inactive manager,
                                                  self-manager, manager
                                                  cycle
  -------------------------------------------------------------------------

### HTTP status guidance

The exact status code is determined by each controller's implementation.
Common expectations are:

  -----------------------------------------------------------------------
  Status                              Meaning
  ----------------------------------- -----------------------------------
  `200 OK`                            Successful read or update

  `201 Created`                       Successful create using
                                      `CreatedAtAction`

  `400 Bad Request`                   Validation or business-rule failure
                                      returned as Bad Request

  `401 Unauthorized`                  Missing or invalid authentication

  `403 Forbidden`                     Authenticated caller lacks
                                      permission

  `404 Not Found`                     Resource does not exist, where
                                      controller maps it to Not Found

  `409 Conflict`                      Possible for conflicts if the API
                                      explicitly maps them this way
  -----------------------------------------------------------------------

Do not fail a test solely because an endpoint returns `400` instead of
`404` unless the API contract requires a specific status. Check both the
response status and the error message, then make the API behavior
consistent.

------------------------------------------------------------------------

## 13. Pre-Merge / Pre-Push Checklist

### Build and automated tests

-   [ ] `dotnet restore` completes successfully.
-   [ ] `dotnet build` completes with no errors.
-   [ ] `dotnet test` completes successfully.
-   [ ] No unresolved merge conflicts.
-   [ ] No local-only secrets or credentials are committed.

### Authentication and authorization

-   [ ] Login returns a valid access token.
-   [ ] Refresh flow works and old/revoked tokens are rejected according
    to the implementation.
-   [ ] Logout revokes the refresh token.
-   [ ] `me` returns the authenticated user.
-   [ ] Change-password validation works.
-   [ ] Missing token returns `401` on protected endpoints.
-   [ ] Missing permission returns `403`.
-   [ ] Admin permissions are seeded and assigned as expected.
-   [ ] Organization permissions exist, policies are registered, and the
    intended roles have the required permissions.

### Users, Roles, and Permissions

-   [ ] User CRUD and status operations work.
-   [ ] Role assignment and retrieval work.
-   [ ] Last active Admin protections work.
-   [ ] Role CRUD works.
-   [ ] Role-permission assignment works.
-   [ ] Permission listing and role permission lookup work.

### Organization

-   [ ] Department CRUD works.
-   [ ] Department hierarchy is correct.
-   [ ] Department activation/deactivation endpoints are present in the
    controller and work.
-   [ ] Department deactivation checks active employees.
-   [ ] Employee CRUD and status operations work.
-   [ ] Duplicate employee number/email are rejected.
-   [ ] Employee department and manager relationships are correct.
-   [ ] Manager cycles are rejected.
-   [ ] User--Employee linking rejects inactive or already-linked
    employees.
-   [ ] DTOs return expected related names (department, manager,
    employee).

### Database

-   [ ] All required migrations are present.
-   [ ] Migrations have been applied to the intended database.
-   [ ] `Departments.IsActive` exists and is non-nullable.
-   [ ] Existing departments have the expected default active state.
-   [ ] No unintended schema changes are included.

------------------------------------------------------------------------

## 14. Known Review Points Before Calling the Work Complete

The following are important code-review checks identified while
reviewing the shared implementation snippets. They should be confirmed
in the current branch before merge:

1.  **Department controller actions:** The shared
    `DepartmentsController` snippet showed five actions. Add or verify
    the `activate` and `deactivate` actions if the intended API count
    includes seven department endpoints.
2.  **Department authorization:** Verify the exact policy names for
    create, read, update, activate, and deactivate. Confirm the matching
    permission codes are seeded and assigned to the appropriate role.
3.  **Department parent navigation:** If `DepartmentDto` contains
    `ParentDepartmentName`, make sure repository queries include the
    parent or project the parent name; a generic repository query
    without `Include` may return it as null.
4.  **Department update tracking:** Use a tracked entity for updates
    (for example, `GetByIdForUpdateAsync`) so changes are persisted
    reliably.
5.  **Department hierarchy integrity:** Prevent both self-parenting and
    indirect parent cycles.
6.  **Department deactivation:** Call `HasActiveEmployeesAsync` before
    deactivation if the business rule prevents deactivating a department
    that still has active employees.
7.  **Employee list navigation loading:** The generic repository does
    not automatically include `Department` and `Manager`. Ensure the
    employee list uses an include-aware query or DTO projection so
    related names are populated.
8.  **User employee navigation refresh:** When `EmployeeId` changes in
    `UserService.UpdateAsync`, ensure the `Employee` navigation is
    reloaded before mapping the response. If it was already loaded by
    `Include`, mark the reference as not loaded before calling
    `LoadAsync`.
9.  **Role assignment consistency:** If removing existing roles succeeds
    but adding requested roles fails, consider a transaction or rollback
    strategy so a user is not unintentionally left without the expected
    roles.
10. **DTO/body accuracy:** Confirm all example request bodies against
    the actual request DTOs. This document is a handover and test guide,
    not a replacement for the source code contract.

------------------------------------------------------------------------

## 15. How to Run Locally

From the solution directory:

``` powershell
dotnet restore
dotnet build
dotnet test
```

Run the API project:

``` powershell
dotnet run --project src/ERP.API
```

Use the actual HTTPS URL printed by the application. The examples in
this document use:

``` text
https://localhost:7220
```

If the local port changes, update the Postman `baseUrl` variable.

------------------------------------------------------------------------

## 16. Final Handover Summary

The work described in this document covers the backend foundation and
API areas discussed for FINORA:

-   Layered backend architecture.
-   ASP.NET Core Identity integration.
-   JWT authentication and refresh-token workflow.
-   Role and permission management.
-   Permission-based authorization.
-   User management and optional User--Employee association.
-   Organization departments and department hierarchy.
-   Employee management, department relationship, and manager hierarchy.
-   EF Core configurations and database migrations.
-   Postman success, failure, and authorization test planning.

**Before merging or pushing:** run the build and tests, execute the
Postman test matrix, update the test results with actual outcomes, and
resolve the review points above. Do not mark a test as passed until it
has been executed against the current branch and intended database.
