# Phase 15 — Reporting & Management Insights

## Delivered
- `GET /api/v1/reports/payroll-detail`: detailed payroll report for a year/month and optional currency. Includes employee, department, base salary, earnings, gross, taxable income, income tax, employee/employer insurance, deductions, net pay, and component breakdown.
- `GET /api/v1/reports/workforce`: attendance status/worked-time summary and leave request/day summary for a bounded date range (maximum 367 days).
- Both endpoints apply `DepartmentScope` before aggregating employee records. Payroll run header totals are not exposed as substitutes for scoped row totals.
- React reporting workspace with period/currency/date filters, payroll detail table, department cost summary, CSV export (UTF-8 BOM), and browser print / Save as PDF.

## Important constraints
- CSV is provided; native XLSX generation is not included.
- PDF uses browser print. It is not a digitally signed or server-rendered PDF.
- Department breakdown is based on the employee's current department field, not a historical department snapshot captured at payroll calculation time.
- Tax and insurance values are those stored on payroll lines; the report does not determine legal tax compliance.
- The report endpoints only include employees visible through the existing department scope. Verify access using accounts assigned to different departments before production deployment.

## Validation
- Source-level review and ZIP integrity check completed.
- Full `npm run build`, Vitest suite, and `dotnet build` were not executed in this environment. Run them on a Windows machine with Node dependencies and .NET 8 SDK installed.
