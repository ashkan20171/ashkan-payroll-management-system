# Phase 19 — Accounting integration framework

## Delivered
- Configurable source-to-ledger account mappings with debit/credit side.
- Admin-only mapping maintenance API: `GET/PUT /api/v1/accounting-integration/mappings`.
- React workspace under **Accounting integration** for maintaining mappings and preparing a transfer package.
- Batch preparation for approved, paid, or closed payroll periods.
- Server-side department scoping is applied before batch payload generation.
- Journal balance validation; an unbalanced package is not persisted.
- Idempotency key includes payroll run and initiating user, preventing duplicate batches for the same scope/user while avoiding sharing a restricted payload with another user.
- Batch list and detail endpoints; detail access is limited to the creator or SystemAdmin.
- SystemAdmin can record an external Accepted/Rejected result and external reference.
- Audit events for mapping changes, batch preparation, and recorded external results.

## API
- `GET /api/v1/accounting-integration/mappings`
- `PUT /api/v1/accounting-integration/mappings` (SystemAdmin)
- `POST /api/v1/accounting-integration/batches/prepare` with `{ "year": 2026, "month": 12 }`
- `GET /api/v1/accounting-integration/batches`
- `GET /api/v1/accounting-integration/batches/{id}` (creator or SystemAdmin)
- `POST /api/v1/accounting-integration/batches/{id}/result` (SystemAdmin; Accepted/Rejected)

## Important integration boundary
This phase creates a versioned JSON transfer package and tracks a manually reported external result. It does **not** make an outbound connection to an accounting/ERP product. A real connector requires the target product name, API contract, authentication method, tenant/company identifier, and sandbox credentials. No external credentials are stored in the application database. The example account mappings are placeholders and must be replaced with the approved chart of accounts.

## Database
Run `docs/phase19-schema.sql` once against the Ashkan Payroll SQL Server database after taking a backup. The two tables are `AccountingAccountMappings` and `AccountingIntegrationBatches`.

## Validation
- Source files and generated ZIP structure inspected.
- Full React build and .NET 8 build were not executed in this environment; run `npm ci && npm run build` in `frontend` and `dotnet build AshkanPayroll.sln` from the solution root on a machine with the .NET 8 SDK.
- Validate account mappings and sample journal payloads with Finance before importing into a live ledger.
