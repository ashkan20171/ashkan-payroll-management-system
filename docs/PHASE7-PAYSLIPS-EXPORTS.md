# Phase 7 — Payslips and Payroll Exports

## Delivered
- Individual bilingual payslip print layout for each employee in a calculated payroll run.
- Print stylesheet targets the payslip only; users can select Save as PDF in the browser print dialog.
- Payroll line export as UTF-8 CSV with BOM, compatible with Excel and common spreadsheet tools.
- Payroll-period summary CSV export.
- Exports include gross pay, taxable income, income tax, employee/employer insurance, other deductions, net pay, currency and period metadata where applicable.

## Important boundaries
- The payslip is rendered client-side from the persisted payroll-run details returned by the API. It is not a digitally signed or tamper-proof legal document.
- PDF creation uses the browser print-to-PDF workflow; no server-side PDF renderer is bundled.
- CSV is provided instead of a native XLSX workbook in this phase.
- Stimulsoft is not bundled or claimed as integrated. It requires the appropriate licensed package/runtime and report templates. A later phase can add a Stimulsoft report service once the licensing/runtime choice is confirmed.
- The payslip currently uses the employee name and payroll line values available in the existing API; bank details, employer tax identifiers, detailed earning component rows, leave balances and statutory notices are not yet part of the payslip contract.

## Verification
- ZIP integrity and source presence are checked.
- `npm run build`, .NET build, browser print rendering and Excel interoperability were not executed in this packaging environment.
