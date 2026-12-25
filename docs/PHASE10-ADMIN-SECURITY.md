# Phase 10 — Organization Administration & Security

## Delivered
- Department update and soft-deactivation API endpoints with duplicate-code validation.
- Department administration UI: create, edit, deactivate, list.
- User administration UI: create user, change role, enable/disable account.
- Audit history UI backed by the existing SystemAdmin-only audit API.
- Audit events added for contract creation and contract status changes.
- Employee list routing corrected to use the API-backed HR workspace rather than the old hard-coded sample table.
- Employee create/update/deactivate endpoints remain available; employee edit form is not yet exposed in the UI.

## Access boundaries
- Department and contract write endpoints are restricted to `SystemAdmin` and `HR`.
- User management and audit history are restricted to `SystemAdmin`.
- This phase does **not** implement row-level department scoping. Existing role authorization is not equivalent to restricting users to employees in assigned departments.
- Contract creation/status APIs exist, but a dedicated contract editor/action panel is not yet exposed in the UI.

## Operational notes
- User creation requires a temporary password that meets the configured ASP.NET Core Identity password policy.
- Role changes replace the user's current role set with the selected single role.
- Department deactivation is soft; historical employee and payroll references are preserved.
- Audit log UI displays the latest page returned by the existing API; pagination controls are not included yet.

## Validation status
- ZIP integrity and key source-file presence were checked.
- A full React production build and .NET build were not run in this environment. Validate with `npm ci && npm run build` in `frontend`, and `dotnet build AshkanPayroll.sln` from the solution root on a machine with the .NET 8 SDK.
- Apply the normal EF Core migrations from the existing project before first run; no new database entity/table was introduced in this phase.
