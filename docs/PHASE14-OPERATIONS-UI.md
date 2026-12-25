# Phase 14 — Payroll operations UI

## Delivered
- Payroll-period adjustment workspace: lists period adjustments and creates earning/deduction entries with taxable flag.
- CSV export for period adjustments.
- Overtime amount helper: computes `hours × hourly rate × organization multiplier`; the resulting amount is copied into an earning adjustment for review and submission.
- Leave entitlement workspace: lists annual entitlement, carry-over, approved annual leave used, and remaining balance; HR/SystemAdmin can set annual and carry-over days through the existing API.
- Payroll reconciliation indicator compares the sum of employee gross lines with the payroll run gross total.

## Important calculation boundaries
- Overtime helper is a transparent calculator only. It does not infer a statutory multiplier, base-hour divisor, weekend/holiday treatment, or jurisdictional law. The operator must use an approved organization policy and review the result before saving.
- Overtime is stored as a normal earning adjustment, not as a separately audited attendance-derived calculation.
- Leave balance is calculated by the existing API from entitlement plus carry-over minus approved annual leave requests. Partial-year accrual, negative-balance policy, carry-over expiry, and leave cash-out are not implemented.
- Reconciliation currently checks gross pay totals only. It is not a full accounting ledger reconciliation and does not block approval automatically.
- Adjustments are read from the API for the selected year/month and are prevented by the backend from being added to Approved, Paid, or Closed periods.
- CSV is Excel-friendly UTF-8; native XLSX is not included.

## Validation
- Source-level checks and ZIP integrity were performed.
- React production build and .NET build were not executed in this environment. Run `npm install && npm run build` in `frontend`, then `dotnet build AshkanPayroll.sln` on a machine with .NET 8 SDK.
- No database schema change was introduced in this phase; Phase 13 schema must already be applied.
