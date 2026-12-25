# Phase 12 — Administration UI and HR editing

## Delivered
- SystemAdmin administration page now has a user-to-department assignment editor. It loads existing assignments and replaces them through the protected `/api/v1/users/{userId}/departments` endpoint.
- Employee workspace now exposes the existing server-scoped employee update endpoint through an edit form.
- Employee contracts workspace now supports create, edit, and status changes using the existing scoped contract endpoints.
- Added typed frontend service methods for department assignment replacement and contract updates.
- Added responsive styling for access checkboxes and contract editor.

## Security and behavior
- Department assignment API remains SystemAdmin-only. The backend remains responsible for authorization and row-level department filtering; UI controls are not the security boundary.
- Contract editing cannot change the employee association, matching the backend validation.
- Users without department assignments continue to receive no employee-linked records; SystemAdmin retains the documented bypass.
- Reports/analytics must only be made available to roles for which the backend endpoint has fully scoped results. This phase does not broaden analytics permissions.

## Validation
- ZIP integrity and key source presence checked.
- React production build and .NET 8 build were not run in this environment. Validate with `npm ci && npm run build` in `frontend` and `dotnet build AshkanPayroll.sln`.
- No database schema change in this phase; Phase 11 SQL migration remains required if not yet applied.
