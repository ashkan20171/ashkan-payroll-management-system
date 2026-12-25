# Phase 8 — Management Analytics

## Delivered
- New authenticated `GET /api/v1/payroll/analytics` endpoint.
- Optional year and currency filters.
- Aggregated totals for gross payroll, deductions, net payroll and run count.
- Monthly payroll series and run-status distribution.
- Department-level gross/net/deduction breakdown based on the latest eligible payroll run's employee snapshots.
- React dashboard analytics panel with year/currency filters, KPI cards, monthly gross/net bars and department comparison.
- Reports navigation now opens the API-backed analytics view.

## Data semantics
- Only payroll runs in Calculated, PendingApproval, Approved or Paid status are included.
- Currency filter defaults to IRR in the UI to avoid summing different currencies together. Change the filter to EUR or USD to inspect those periods.
- Department allocation uses the employee's current `Department` field, not a historical department snapshot captured at payroll calculation time. Historical org restructuring may therefore affect department reporting.
- The latest department breakdown reflects only the latest eligible run matching the selected filters.
- Existing dashboard employee list, activity feed and other summary visuals remain demo/sample data and are not represented as live analytics.

## Data model consistency repair
This phase also reconciles fields already used by the Phase 5 payroll calculation and EF mapping but absent from the domain model in the packaged source: `PayrollRun.JurisdictionCode` and `PayrollLine` taxable-income/tax/insurance breakdown fields. EF mappings and the run-list projection now include the jurisdiction code. Apply a new EF Core migration if the database was created from an earlier phase.

## Verification
- ZIP archive integrity and key source presence checked.
- `npm run build`, .NET build, SQL Server query execution and browser integration tests were not run in this packaging environment.

## Migration
Generate and apply a migration in Visual Studio Package Manager Console or PowerShell:
```powershell
dotnet ef migrations add Phase8AnalyticsModelReconciliation -p backend/src/AshkanPayroll.Infrastructure -s backend/src/AshkanPayroll.Api
dotnet ef database update -p backend/src/AshkanPayroll.Infrastructure -s backend/src/AshkanPayroll.Api
```
A SQL Server fallback is provided at `docs/phase8-schema-reconciliation.sql`. Review it against the actual database before execution.
