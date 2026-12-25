# Phase 3 — HR Operations

This milestone adds SQL-backed employee contract, attendance and leave-request APIs.

## Endpoints

| Method | Route | Roles | Purpose |
|---|---|---|---|
| GET | `/api/v1/contracts?employeeId=` | SystemAdmin, HR, Payroll, Viewer | List contracts |
| POST | `/api/v1/contracts` | SystemAdmin, HR | Create draft contract |
| PATCH | `/api/v1/contracts/{id}/status` | SystemAdmin, HR | Change contract status |
| GET | `/api/v1/attendance?from=&to=&employeeId=` | SystemAdmin, HR, Payroll, Viewer | Attendance query |
| POST | `/api/v1/attendance` | SystemAdmin, HR | Create attendance record |
| PUT | `/api/v1/attendance/{id}` | SystemAdmin, HR | Update attendance times/status |
| GET | `/api/v1/leave-requests?employeeId=&status=` | SystemAdmin, HR, Payroll, Viewer | List leave requests |
| POST | `/api/v1/leave-requests` | SystemAdmin, HR | Submit a leave request |
| PATCH | `/api/v1/leave-requests/{id}/review` | SystemAdmin, HR | Approve or reject a pending request |

## Data rules

- Contract numbers are unique. Contract salary is stored as decimal(18,2), and currency is an ISO-style three-character code.
- A contract is created as Draft. Activation of an already expired contract is rejected.
- One attendance record per employee and work date is enforced by a unique database index.
- Worked minutes are calculated from check-in, check-out and break minutes; negative durations are rejected.
- Leave requests require a positive requested day count and valid date range.
- Approval is blocked when another approved leave overlaps the same employee's requested date range.
- Approved records are not silently overwritten. Corrections should be performed through explicit administrative workflows.

## Apply database changes

For a development database created with EF Core `EnsureCreated`, `EnsureCreated` does not evolve an existing schema. Use the migration workflow below after adding the entities:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add Phase3HrModules --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api --output-dir Persistence/Migrations
dotnet ef database update --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api
```

Review the generated migration before applying it to any non-disposable database. Back up the database first.

## Important scope boundary

This phase supplies API and persistence foundations plus typed React API clients. It does not claim that statutory holiday calendars, shift policies, overtime premiums, leave accrual balances, biometric device integrations or country-specific labor-law calculations are complete. Those require configurable policies and jurisdiction-specific decisions.
