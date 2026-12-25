# Phase 21 — Management dashboards and operational visibility

## Delivered
- Added `GET /api/v1/management-dashboard/finance` for SystemAdmin and Payroll roles. It summarizes approved, paid, and closed payroll lines by currency, outstanding approval steps, and payroll runs that contain employees inside the caller’s department scope.
- Added `GET /api/v1/management-dashboard/hr` for SystemAdmin and HR roles. It reports scoped headcount, active/inactive employees, pending leave requests, current-month attendance, department composition, and contracts ending within 60 days.
- Added a bilingual React management workspace with Finance and HR views, year selection, refresh, KPIs, and tabular breakdowns.
- Existing authorization and DepartmentScope are applied server-side; the client does not decide access.

## Access
- Finance endpoint: `SystemAdmin`, `Payroll`.
- HR endpoint: `SystemAdmin`, `HR`.
- Finance monetary totals are grouped by currency and are never added across currencies.
- Payroll run status counts are restricted to runs containing at least one employee in the caller’s department scope.
- HR counts and breakdowns are calculated only from employees in the caller’s department scope.

## Known limitations
- The HR attendance tile covers the current UTC month through today; it is not a user-selectable date range.
- Contract expiry is a 60-day count, not a notification workflow.
- The dashboards are request/refresh based; SignalR or push-based real-time updates are not implemented.
- Document upload/storage lifecycle and automated backup/restore are not included in this phase.
- The existing home dashboard still contains legacy sample/demo cards; use the new Management dashboards page for API-backed manager metrics.

## Validation
- Source and ZIP structure checks were performed.
- React production build and .NET build were not run in this environment: frontend dependencies are not installed and the .NET SDK is unavailable.
- No database schema change is required for this phase.

## Run
From `frontend`: `npm install` then `npm run build`.
From the solution root on a machine with .NET 8 SDK: `dotnet build AshkanPayroll.sln`.
