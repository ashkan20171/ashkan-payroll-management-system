# Phase 18 — Accounting export integration foundation

## Delivered
- Added `GET /api/v1/reports/accounting-journal?year=YYYY&month=MM&currency=XXX`.
- Added a Reports workspace action that downloads the accounting journal CSV.
- Export is restricted to `SystemAdmin` and `Payroll` roles.
- The API requires an Approved, Paid, or Closed payroll run and verifies the requested currency against the run.
- Employee rows are filtered through the server-side department scope before export.
- Debit and credit totals are checked before a file is returned; unbalanced journals are rejected.
- Successful exports are written to the audit log.
- CSV uses UTF-8 BOM, invariant decimal formatting, quoted fields, and spreadsheet-formula prefix protection.

## Journal mapping (template only)
The export currently uses example account codes: `6100-SALARIES`, `6110-EMPLOYER-INSURANCE`, `2100-NET-PAYABLE`, `2110-INCOME-TAX-PAYABLE`, `2120-EMPLOYEE-INSURANCE`, `2130-OTHER-DEDUCTIONS`, and `2140-EMPLOYER-INSURANCE`. These are **not** a prescribed chart of accounts. Map them to the organization's approved ledger accounts before importing into accounting software.

The journal is generated from payroll line snapshots. Other deductions are calculated as `max(0, deductions - income tax - employee insurance)`. If the source payroll line does not reconcile to the generated journal within 0.01 currency units, export is rejected.

## API usage
`GET /api/v1/reports/accounting-journal?year=2026&month=12&currency=EUR`

The endpoint returns a downloadable CSV. It does not directly post entries to an external ERP/accounting product, create OAuth connections, or run unattended schedules. Those require target-system credentials, account mapping approval, and an integration contract.

## Database
No new database table or schema migration is required. The existing `AuditLogs` table records successful exports.

## Validation status
- Source changes and expected files were inspected.
- `npm install` did not complete within the available execution window, so the React production build was not run.
- .NET SDK is not installed in this environment, so `dotnet build` and SQL Server integration tests were not run.
- Before production use, validate account mapping, sample journal imports, tax/insurance ledger treatment, and reconciliation with the organization's finance team.
