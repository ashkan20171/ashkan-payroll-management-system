# Phase 2 Security Notes

## Identity and roles
ASP.NET Core Identity stores password hashes and role memberships in SQL Server. Roles are seeded as `SystemAdmin`, `HR`, `Payroll`, and `Viewer`.

## Authorization
Controllers enforce role checks server-side. The `Employees.Read`, `Employees.Write`, and `Payroll.Manage` policies are registered for future module controllers.

## Audit
Successful sign-ins, employee create/update/deactivate operations, and department creation are recorded with actor, entity, action, UTC timestamp and IP address where available. Audit log access is restricted to SystemAdmin.

## Development bootstrap
The development administrator is created only when `BootstrapAdmin:Password` is configured. Use .NET user-secrets. Never commit secrets.

## Known limitations
Access tokens are short-lived; refresh-token rotation, MFA, password recovery, email verification, fine-grained tenant isolation and production cookie/BFF deployment remain planned hardening work. Phase 2's browser token storage is for local development only.
