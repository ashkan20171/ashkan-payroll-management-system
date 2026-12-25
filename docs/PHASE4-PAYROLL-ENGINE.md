# Phase 4 — Payroll Engine

## Scope
- Configurable earning/deduction components, fixed amount or percentage of base salary.
- Employee-specific component assignments with effective dates and optional amount override.
- Monthly payroll runs, immutable calculated line-item snapshots, review/approval and paid status.
- Role-gated API endpoints and a typed React API client.

## Workflow
1. Create a monthly run with a unique year/month and currency.
2. Configure pay components and assign applicable components to employees.
3. Calculate the run. The calculation uses an active contract overlapping the month (latest start date); if none exists, it uses the employee base salary.
4. Submit the calculated run for approval.
5. A SystemAdmin approves it.
6. Payroll/SystemAdmin marks the approved run as paid.

## API
- `GET/POST /api/v1/payroll/components`
- `POST /api/v1/payroll/employee-components`
- `GET/POST /api/v1/payroll/runs`
- `POST /api/v1/payroll/runs/{id}/calculate`
- `POST /api/v1/payroll/runs/{id}/submit`
- `POST /api/v1/payroll/runs/{id}/approve`
- `POST /api/v1/payroll/runs/{id}/mark-paid`
- `GET /api/v1/payroll/runs/{id}`

## Important calculation boundary
This is a configurable gross-to-net foundation, not a jurisdiction-compliant payroll calculator. It does not yet calculate income tax, social insurance, statutory caps, overtime premiums, proration for partial months, unpaid absence deductions, garnishments or country-specific rules. Those must be introduced as versioned jurisdiction policies with effective dates and verified rules before production payroll use. Currency conversion is not performed; each run uses one currency.

## Database update
Create and review an EF Core migration before updating the Phase 3 database:

```powershell
dotnet ef migrations add Phase4PayrollEngine --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api --output-dir Persistence/Migrations
dotnet ef database update --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api
```

Back up the database first. Do not use `EnsureCreated` to evolve an existing database.
