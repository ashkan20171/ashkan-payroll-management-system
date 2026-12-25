# Ashkan Payroll

A bilingual (Persian/English), RTL/LTR-ready payroll and workforce management platform.

## Phase 1 scope

- React + TypeScript + Vite responsive dashboard.
- Persian-first interface with English switching.
- Light and dark themes.
- Dashboard overview, workforce chart, department distribution, recent activity and employee directory preview.
- Initial ASP.NET Core Web API using a Clean Architecture-style separation (Domain, Application, Infrastructure, API).
- SQL Server persistence model and employee list/detail/create endpoints.
- PWA manifest and frontend API client foundation.

> Dashboard values and employee rows shown in the UI are explicitly demo data. The employee API is a separate SQL-backed foundation; authentication, payroll calculations, approval workflows and production data integration are not represented as complete in Phase 1.

## Requirements

- Node.js 20.19+ or 22.12+
- .NET 8 SDK
- SQL Server 2019+ or SQL Server LocalDB for local development
- Visual Studio 2022 (17.8+) or VS Code

## Run frontend

```bash
cd frontend
npm install
cp .env.example .env.local
npm run dev
```

Open http://localhost:5173.

## Run backend

1. Ensure SQL Server or LocalDB is installed and update `backend/src/AshkanPayroll.Api/appsettings.json` (or use user-secrets/environment variables) with the `ConnectionStrings:Payroll` connection string.
2. From repository root:

```bash
dotnet restore AshkanPayroll.sln
dotnet run --project backend/src/AshkanPayroll.Api/AshkanPayroll.Api.csproj
```

Swagger is available in Development at `/swagger`; health check is `/health`.

For schema creation, either run `docs/database.sql` in SQL Server Management Studio or add/apply EF Core migrations:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api --output-dir Persistence/Migrations
dotnet ef database update --project backend/src/AshkanPayroll.Infrastructure --startup-project backend/src/AshkanPayroll.Api
```

## Configuration and security notes

- Do not commit production connection strings or credentials. Use .NET user-secrets, environment variables, or a secret manager.
- The current API is an unauthenticated development foundation. Do not expose it publicly until authentication, authorization, validation, audit logging, rate limiting, and secure deployment settings are implemented.
- Configure CORS origins explicitly for each environment.
- Salary and payroll rules must be configured for the applicable jurisdiction and effective date; do not assume one country's tax or insurance rules.
- Demo figures are illustrative and are not financial calculations.

## Project layout

```text
AshkanPayroll.sln
├── frontend/                         React + TypeScript + Vite PWA
├── backend/src/
│   ├── AshkanPayroll.Api/             HTTP endpoints and composition root
│   ├── AshkanPayroll.Application/     Use-case contracts and DTOs
│   ├── AshkanPayroll.Domain/          Core employee entity
│   └── AshkanPayroll.Infrastructure/  EF Core / SQL Server persistence
├── docs/database.sql
└── tests/
```

## Roadmap

- Phase 2: authentication, RBAC, organization/department setup, employee CRUD API and audit trail.
- Phase 3: employee CRUD screens, attendance, leave and contract management.
- Phase 3: attendance, leave and contract management.
- Phase 4: configurable payroll engine, earning/deduction components, payroll runs and approvals.
- Phase 5: jurisdiction-specific tax/insurance configuration, payslips, exports and Stimulsoft reporting.
- Phase 6: automated tests, security hardening, observability and production deployment.

## Phase 2 — Security & Organization

Phase 2 adds:

- JWT bearer authentication with 30-minute access tokens and account lockout after five failed attempts.
- ASP.NET Core Identity password hashing and unique-email enforcement.
- Role-based authorization: `SystemAdmin`, `HR`, `Payroll`, `Viewer`.
- User administration endpoints for SystemAdmin (create users, assign a role, enable/disable accounts).
- Department listing and creation.
- Employee update and soft-deactivation endpoints.
- Audit events for successful logins and employee/department changes, with a paginated admin-only audit endpoint.
- A bilingual-ready sign-in gate in the React app and token-aware API client.

### Development bootstrap

A bootstrap administrator is created only when a bootstrap password is explicitly configured. Set it with user-secrets for local development (recommended):

```powershell
cd backend/src/AshkanPayroll.Api
dotnet user-secrets init
dotnet user-secrets set "BootstrapAdmin:Password" "Use-A-Unique-Strong-Password!2026"
dotnet user-secrets set "Jwt:Key" "Replace-With-A-Random-Secret-At-Least-32-Characters"
```

Default development email: `admin@ashkan.app`. The password is never hard-coded in source. Change the sample email via `BootstrapAdmin:Email` if desired.

The Phase 2 local connection string uses a separate database named `AshkanPayroll_Phase2` so that the Phase 1 database is not silently modified. `EnsureCreated` initializes a new local development database. Non-Development environments use EF Core migrations; create and review migrations before deployment. No production migration is bundled in this milestone.

### Authorization matrix

| Capability | SystemAdmin | HR | Payroll | Viewer |
|---|---:|---:|---:|---:|
| View employees/departments | Yes | Yes | Yes | Yes |
| Create/update/deactivate employees | Yes | Yes | No | No |
| Create departments | Yes | Yes | No | No |
| Manage users and roles | Yes | No | No | No |
| View audit log | Yes | No | No | No |
| Payroll management policy | Yes | No | Yes | No |

### API routes

- `POST /api/v1/auth/login`, `GET /api/v1/auth/me`
- `GET/POST /api/v1/users`, `GET /api/v1/users/roles`, `PATCH /api/v1/users/{id}/roles`, `PATCH /api/v1/users/{id}/status`
- `GET/POST /api/v1/departments`
- `GET/POST/PUT/DELETE /api/v1/employees`
- `GET /api/v1/audit-logs?page=1&pageSize=25`

`DELETE /employees/{id}` performs a soft deactivation rather than deleting payroll-related employee history.

### Security notes

- JWT signing key and bootstrap administrator password must be overridden with user-secrets/environment secrets; do not use the development key in a deployed environment.
- Access tokens are short-lived. Refresh-token rotation, MFA, password reset and email verification are future hardening tasks.
- The current React sign-in gate stores the access token in browser local storage for this development milestone. For a production deployment, prefer a backend-for-frontend or secure, HttpOnly, SameSite cookies and add CSRF protections as appropriate.
- User/role administration and audit data are enforced by server-side authorization; hiding a UI control is never treated as security.


## Phase 3 — HR Operations

Phase 3 adds contract management, attendance records and leave request workflows:
- SQL-backed employee contracts with unique contract numbers, contract type/status, dates, currency and salary.
- Attendance records with one-record-per-employee-per-day uniqueness and worked-minute calculation.
- Leave requests with pending/approved/rejected states and overlap protection on approval.
- Role-protected API controllers and typed React API clients in `frontend/src/services/hrApi.ts`.
- Full endpoint and migration notes in `docs/PHASE3-HR-MODULES.md`.

After updating an existing Phase 2 database, create and apply the `Phase3HrModules` EF Core migration as documented. Do not rely on `EnsureCreated` to evolve an existing database.


## Phase 4 — Payroll Engine

Adds configurable pay components, employee-specific component assignments, monthly payroll runs, calculation snapshots, submission, approval and paid status. See `docs/PHASE4-PAYROLL-ENGINE.md` for workflow, endpoints, limitations and migration instructions.

The current calculator is intentionally limited to base salary plus configured earning/deduction components. It is not yet a statutory tax/social-insurance or jurisdiction-compliant net-pay engine.
\n\n## Phase 5 — Tax & Insurance Foundation\nSee `docs/PHASE5-TAX-INSURANCE-PAYSLIP.md`. Tax and insurance rules are configurable by jurisdiction and effective date; no statutory rates are assumed.\n\n\n## Phase 6 — Payroll Operations UI\nSee `docs/PHASE6-PAYROLL-UI.md` for the payroll run and tax/insurance workspaces.\n\n\n## Phase 7 — Payslips & Exports\nSee `docs/PHASE7-PAYSLIPS-EXPORTS.md` for printable bilingual payslips and CSV exports.\n\n\n## Phase 8 — Management Analytics\nSee `docs/PHASE8-ANALYTICS.md` for the payroll analytics API and live dashboard reports.\n\n\n## Phase 9 — HR Operations\nSee `docs/PHASE9-HR-OPERATIONS.md` for the employee, attendance and leave workspaces.\n

## Phase 10 — Organization administration & security

See [`docs/PHASE10-ADMIN-SECURITY.md`](docs/PHASE10-ADMIN-SECURITY.md) for department management, user/role administration, audit history, access boundaries, and validation status. The administration workspace is available under **Settings** and is restricted by the backend to SystemAdmin for user and audit operations.


## Phase 11 — Department-scoped access

See [`docs/PHASE11-ACCESS-AND-HR.md`](docs/PHASE11-ACCESS-AND-HR.md). This phase adds server-side department assignment filters and contract update API. Apply `docs/phase11-schema.sql` before running the updated API.


## Phase 12 — Administration UI and HR editing

See [`docs/PHASE12-ADMIN-UI.md`](docs/PHASE12-ADMIN-UI.md) for user department assignment UI, employee editing, and contract create/edit/status workflows.


## Phase 13 — Payroll operations

See [`docs/PHASE13-PAYROLL-OPERATIONS.md`](docs/PHASE13-PAYROLL-OPERATIONS.md). Apply [`docs/phase13-schema.sql`](docs/phase13-schema.sql) after taking a database backup.

## Phase 14 — Payroll operations UI

The payroll workspace now exposes period adjustments, CSV export, an overtime amount helper using an operator-selected policy multiplier, leave entitlement/balance management, and a gross-pay reconciliation indicator. See [`docs/PHASE14-OPERATIONS-UI.md`](docs/PHASE14-OPERATIONS-UI.md) for calculation boundaries and validation steps.

## Phase 15 — Reporting & management insights

See [`docs/PHASE15-REPORTING.md`](docs/PHASE15-REPORTING.md) for payroll detail reporting, workforce summaries, department-scoped aggregation, CSV export, and print-to-PDF workflow.


## Phase 16 — Payslip documents

See [`docs/PHASE16-PAYSLIP-DOCUMENTS.md`](docs/PHASE16-PAYSLIP-DOCUMENTS.md). This phase adds issuance metadata, employee receipt acknowledgement/dispute, access-scoped payslip details and a print-ready UI. Apply [`docs/phase16-schema.sql`](docs/phase16-schema.sql) before running the new endpoints. PDF creation uses browser Print → Save as PDF; server-side PDF storage and legally qualified digital signatures are not included.


## Phase 17 — Employee portal & notifications

See [`docs/PHASE17-EMPLOYEE-PORTAL-NOTIFICATIONS.md`](docs/PHASE17-EMPLOYEE-PORTAL-NOTIFICATIONS.md). Adds personal in-app notifications, payslip issuance notifications, and optional SMTP email notices without attaching sensitive salary data.


## Phase 18 — Accounting integration foundation

See [`docs/PHASE18-ACCOUNTING-INTEGRATION.md`](docs/PHASE18-ACCOUNTING-INTEGRATION.md). Adds a department-scoped, role-protected, balanced accounting journal CSV export for approved/paid/closed payroll periods, plus audit logging and a Reports UI download action. No external accounting system is directly connected in this phase.

## Phase 19 — Accounting integration framework

Phase 19 adds configurable ledger account mappings, a department-scoped and balanced JSON accounting batch, idempotency protection, batch history, and manual external-result tracking. See `docs/PHASE19-ACCOUNTING-CONNECTORS.md` and apply `docs/phase19-schema.sql` once before using the integration workspace. Direct posting to a third-party ERP is not enabled until its API contract and credentials are configured.

## Phase 20 — Enterprise operations

Phase 20 adds a two-stage HR/SystemAdmin payroll approval workflow, an authenticated React approval workspace, audit events for workflow decisions, and the SQL Server schema script. See `docs/PHASE20-ENTERPRISE-OPERATIONS.md` for deployment, security constraints, backup guidance, and validation steps.

### Phase 20 deployment notes

1. Back up SQL Server using the approved DBA runbook.
2. Apply `docs/phase20-schema.sql`.
3. Deploy the API and frontend together; the workflow UI depends on `/api/v1/payroll-workflow`.
4. Verify the HR and SystemAdmin roles exist and are assigned to the intended approvers.
5. Test the complete workflow on a non-production payroll run before production use.

The current staged policy is HR review followed by SystemAdmin final approval. It is not yet a configurable workflow designer. Automated backups, real-time push notifications, and role-specific finance/HR analytics dashboards are not included in this phase; backup instructions are documented as an operational runbook only.


## Phase 21 — Management dashboards

See [`docs/PHASE21-MANAGEMENT-DASHBOARDS.md`](docs/PHASE21-MANAGEMENT-DASHBOARDS.md). Finance and HR dashboards use role-protected API endpoints and apply department scope on the server. No database migration is required.


## Phase 22 — Production readiness

See `docs/PHASE22-PRODUCTION-READINESS.md` for secure employee document endpoints, health checks, rate limiting, Docker deployment, SQL backup/restore scripts and rollout guidance. Apply `docs/phase22-schema.sql` once after a verified backup.


## Phase 23 — Employee documents & real-time notifications

- Added a bilingual employee document workspace with employee selection, upload validation feedback, metadata listing, and authenticated downloads.
- Connected the frontend to the existing employee-document API; server-side role, department-scope, file-signature, and size checks remain authoritative.
- Added an authenticated SignalR notification hub with per-user groups and automatic reconnect in the notification workspace. Notification read-state changes are broadcast to that user's connected clients.
- REST notifications remain available if the SignalR connection is unavailable.
- See `docs/PHASE23-DOCUMENTS-REALTIME.md` for setup, security notes, and verification steps.
"# ashkan-payroll-management-system" 
