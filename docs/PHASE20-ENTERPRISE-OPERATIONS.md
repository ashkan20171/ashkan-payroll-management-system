# Phase 20 — Enterprise Operations

## Implemented in this phase

### Multi-stage payroll approval
- New `PayrollApprovalStep` entity and `PayrollApprovalSteps` table.
- Workflow start is allowed only for a payroll run in `PendingApproval` state.
- Two ordered stages are created: `HR`, then `SystemAdmin`.
- A step can be actioned only by a user holding its required role (SystemAdmin can act as an override).
- Steps must be completed in sequence; a rejection cancels the payroll run; final approval sets the run to `Approved` and records approver/time.
- Start, approval and rejection actions are recorded in the existing audit log.
- React workspace at **Management → Payroll workflow** allows users to start and action the workflow.

## Important workflow constraints
- The two-step chain is a baseline policy, not a configurable workflow designer.
- The current `PayrollController` still contains its legacy direct approval endpoint. Production rollout should disable that shortcut or route it through this workflow, otherwise a sufficiently privileged caller may bypass the staged process.
- Role-based authorization is used; department scope is not applied to approval steps because the workflow is for a payroll run as a whole. If approval must be department-specific, split runs or define explicit approver assignments.
- Notifications are not dispatched by this phase's workflow controller; audit events are recorded.

## Backup and recovery runbook

Take a full SQL Server backup before applying the schema or deploying the application. Example (replace database and path with the actual deployment values):

```sql
BACKUP DATABASE [AshkanPayroll]
TO DISK = N'D:\SQLBackups\AshkanPayroll_before_phase20.bak'
WITH COPY_ONLY, COMPRESSION, CHECKSUM, STATS = 10;
RESTORE VERIFYONLY
FROM DISK = N'D:\SQLBackups\AshkanPayroll_before_phase20.bak'
WITH CHECKSUM;
```

A restore should be rehearsed in a non-production environment. Do not run a production restore over a live database without an approved recovery plan and maintenance window. The application does not implement automated backup scheduling or point-in-time recovery in this phase.

## Schema deployment

Run `docs/phase20-schema.sql` after taking a backup. The script is idempotent for the new table. If the project is using EF Core migrations in your deployment pipeline, create and review a migration instead of mixing schema deployment methods.

## Validation

- Source and route presence were checked in the generated archive.
- Run `npm ci` and `npm run build` in `frontend`.
- Run `dotnet build AshkanPayroll.sln` from the solution root with .NET 8 SDK installed.
- Test HR then SystemAdmin approval, out-of-order attempts, wrong-role attempts, duplicate workflow start, rejection, and final approval in an isolated SQL Server database.
