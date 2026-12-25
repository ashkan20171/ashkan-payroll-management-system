# Phase 6 — Payroll Operations UI

## Implemented
- Replaced the payroll and tax/insurance placeholder routes with working React screens.
- Payroll run workspace: create a period, select currency and jurisdiction, list runs, inspect employee line items.
- Workflow actions are shown according to run status: calculate, submit, approve, mark paid.
- Tax/insurance workspace: jurisdiction filter, effective-from date, create configurable tax and insurance rules, view configured rules.
- Persian/English labels, RTL/LTR direction inherited from the application, responsive layouts, and dark theme styling.
- Uses the typed `payrollApi` service and authenticated API requests from previous phases.

## Notes
- Employee data and the dashboard's high-level KPI cards remain sample/demo data; this phase does not silently present those figures as live API data.
- The current rules form creates one consolidated tax rule and/or one consolidated insurance rule. It reflects the calculation model from Phase 5, not a progressive statutory tax system.
- Payslip PDF generation, Excel export, Stimulsoft report templates, and detailed country-specific compliance are not included yet.
- API authorization still applies. Users must sign in with a role permitted by the endpoint.

## Verification
- Source files and ZIP archive integrity were checked.
- The frontend package build and .NET backend build were not executed in this packaging environment. Run `npm install` / `npm run build` in `frontend`, and build the solution in Visual Studio before deployment.
