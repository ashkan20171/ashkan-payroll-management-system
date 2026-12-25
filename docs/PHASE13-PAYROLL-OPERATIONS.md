# Phase 13 — Payroll operations

## Included
- Period-specific employee payroll adjustments (earning or deduction), with taxable flag and fixed amount.
- Adjustments are included in payroll line items and totals when a run is calculated. Overtime can be recorded as an earning adjustment after the authorized payroll team calculates the amount using the applicable local policy. This phase deliberately does not hardcode a statutory overtime multiplier.
- Leave entitlement ledger by employee and year, with configurable annual days and carry-over days. The balance endpoint subtracts approved Annual leave requests from entitlement.
- Payroll close action: only a Paid run can be closed; the close timestamp and user are retained. Closed runs cannot be recalculated or receive new adjustments.
- Department scope is applied to adjustment and leave-balance reads/writes.

## Important calculation notes
- Payroll adjustments are fixed amounts. The app does not infer hourly rates, overtime eligibility, night/weekend multipliers, taxability, or statutory deductions. HR/Payroll must configure and verify these according to the applicable jurisdiction and contract.
- Leave balance is based on manually configured annual entitlement and carry-over, less approved Annual leave requests. Accrual by month, part-time proration, public holidays, working-day calendars, and negative-balance policy are not implemented.
- Closing is an operational lock, not a cryptographic signature or bank-payment confirmation.

## Database
Run `docs/phase13-schema.sql` against the existing SQL Server database after backup. No destructive changes are performed.

## Validation
ZIP integrity and key source presence were checked. Full React and .NET builds/integration tests were not run in this environment. Validate with `npm ci && npm run build` in `frontend` and `dotnet build AshkanPayroll.sln` on a machine with .NET 8 SDK.
