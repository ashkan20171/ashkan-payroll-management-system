# Phase 11 — Department-scoped access and contract maintenance

## Implemented
- Added `UserDepartmentAccesses` relation mapping users to one or more active departments.
- Added SystemAdmin-only `GET/PUT /api/v1/users/{userId}/departments` endpoints. PUT replaces the full assignment set and writes an audit event.
- Added server-side department scoping for employee list/detail/update/deactivate, contract list/create/update/status, attendance list/create/update, leave list/create/review, and payroll calculation employee selection.
- Added contract update endpoint `PUT /api/v1/contracts/{id}`. Contract employee association is immutable during update.
- SystemAdmin bypasses department scope. Other roles see only assigned department names/codes; users with no assignments see no employee-linked records.
- Assignment matching uses Employee.Department string against Department.Name or Department.Code. New employee records should use one of these canonical values.

## Important operational caveats
- Run the SQL script below before deploying; this phase adds one table.
- Existing non-SystemAdmin users have no department assignments by default and therefore receive empty employee-linked results until an administrator assigns departments.
- This phase does not yet add a department-assignment editor to the React administration page. The API is ready for that UI.
- Payroll run summary totals and historical analytics are still run-level aggregates; they must not be exposed to restricted roles as a substitute for a fully scoped reporting model. Payroll calculation is scoped to the caller's assigned departments, so a non-SystemAdmin payroll operator must have all departments intended for that run assigned.
- Employee update endpoint is scoped server-side, but the React employee editor is not added in this phase.
- Department access is an additional filter, not a replacement for role authorization.

## SQL Server migration script
```sql
CREATE TABLE dbo.UserDepartmentAccesses (
    Id uniqueidentifier NOT NULL CONSTRAINT PK_UserDepartmentAccesses PRIMARY KEY,
    UserId uniqueidentifier NOT NULL,
    DepartmentId uniqueidentifier NOT NULL,
    GrantedAtUtc datetime2 NOT NULL CONSTRAINT DF_UserDepartmentAccesses_GrantedAtUtc DEFAULT SYSUTCDATETIME(),
    GrantedByUserId uniqueidentifier NULL,
    CONSTRAINT FK_UserDepartmentAccesses_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT FK_UserDepartmentAccesses_Departments_DepartmentId FOREIGN KEY(DepartmentId) REFERENCES dbo.Departments(Id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX UX_UserDepartmentAccesses_UserId_DepartmentId ON dbo.UserDepartmentAccesses(UserId,DepartmentId);
```

## Validation
- ZIP integrity and key source presence verified.
- .NET 8 build and frontend production build were not run in this environment. Validate with `dotnet build AshkanPayroll.sln` and `npm ci && npm run build`.
- Verify assignments using a SystemAdmin token, then test each non-admin account with zero, one, and multiple department assignments.
