# Phase 5 — Configurable Tax & Insurance Foundation

## Delivered
- Jurisdiction-scoped, effective-dated tax and insurance rules.
- Admin-only rule creation; payroll/HR/viewer read access.
- Tax calculation supports one consolidated percentage rule, monthly allowance and monthly taxable cap.
- Insurance calculation supports employee and employer percentage contributions with a monthly cap.
- Payroll line snapshots include taxable income, income tax, employee insurance and employer insurance.
- Payroll run stores a jurisdiction code; the run calculation selects rules effective during its payroll month.
- React typed API methods and DTOs for tax and insurance configuration.

## Important scope and legal limitations
This is a configurable calculation foundation, not a country-compliant payroll implementation.
No statutory rate, exemption, tax bracket, social-insurance ceiling, contribution split, rounding rule,
or legal interpretation is preloaded. Configure values only after confirming the applicable country,
employment category, tax year and authoritative rules with a qualified payroll/legal source.
The current tax model is a single percentage applied to taxable income after a monthly allowance
and optional cap. It does not implement progressive brackets, annual reconciliation, tax credits,
family status, residency, special payments, or jurisdiction-specific exemptions.
The current insurance model uses one consolidated rule per jurisdiction/month; split schemes,
multiple funds, employer caps, minimum bases and employee category exceptions are future work.

## API
- `GET/POST /api/v1/payroll/tax-rules`
- `GET/POST /api/v1/payroll/insurance-rules`
- `POST /api/v1/payroll/runs` accepts `jurisdictionCode` (defaults to `GEN`).
- `GET /api/v1/payroll/runs/{id}` includes per-employee tax and insurance breakdown.

## Database
Create and apply an EF Core migration after pulling this phase:
```powershell
dotnet ef migrations add Phase5TaxInsurance -p backend/src/AshkanPayroll.Infrastructure -s backend/src/AshkanPayroll.Api
dotnet ef database update -p backend/src/AshkanPayroll.Infrastructure -s backend/src/AshkanPayroll.Api
```
If `dotnet-ef` is unavailable, install the matching .NET 8 EF tool first.

## Verification
Source-level changes and ZIP integrity are checked. A .NET SDK/SQL Server integration environment
was not available during packaging, so backend compilation, migrations and end-to-end payroll tests
must be run in Visual Studio on the target machine before production use.
