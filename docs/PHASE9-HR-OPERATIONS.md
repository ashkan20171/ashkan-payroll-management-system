# Phase 9 — HR Operations UI

## Delivered
- Replaced employee, attendance and leave placeholder routes with API-backed React workspaces.
- Employee list loads from `/api/v1/employees`, supports search and employee creation, and allows deactivation (soft delete).
- Employee contract list is displayed alongside employee records.
- Attendance workspace loads attendance records and creates daily attendance entries.
- Leave workspace loads leave requests, creates requests, and lets authorized HR/SystemAdmin users approve or reject pending requests.
- Department list is loaded from the departments API to populate employee creation.
- Persian/English labels, RTL/LTR inherited from the shell, responsive forms and dark theme styling.

## API/authorization boundaries
- The UI relies on existing backend role authorization; it does not yet implement per-department or per-unit row-level access.
- Department creation/editing and contract creation/status management remain API-only in this phase.
- Employee editing is not exposed in the new UI yet; deactivation is supported.
- Attendance correction/update endpoint exists in the backend but is not exposed in this UI.
- Leave review is exposed; cancellation and leave balance accrual are not implemented.
- HR module data is fetched on demand; the dashboard's legacy sample employee cards and activity feed remain demo data.

## Validation
- ZIP integrity and key source presence checked.
- `npm run build`, .NET build, SQL Server migration and browser end-to-end tests were not run in this packaging environment.
- No schema change is introduced by this phase; it uses the existing HR entities and API endpoints.
