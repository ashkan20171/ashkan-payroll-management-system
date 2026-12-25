# Phase 22 — Production Readiness

## Delivered

- Employee document API: list, upload and download, restricted to SystemAdmin/HR and existing department scope.
- File allow-list: PDF, PNG and JPEG; maximum 10 MiB; MIME and file signature checked; random storage names; SHA-256 recorded; original names never used as disk paths.
- Files are stored outside the web root. Configure `DocumentStorage:RootPath` to a persistent, access-controlled volume. The upload action records an audit event.
- Readiness and liveness endpoints: `/health/live` and `/health/ready`; readiness checks SQL Server.
- API fixed-window rate limit (120 requests/minute per remote IP) and baseline security response headers. Swagger remains Development-only.
- Dockerfiles, compose topology, Nginx SPA/API proxy and SQL Server Developer container for local evaluation.
- PowerShell SQL Server backup with CHECKSUM/VERIFYONLY and a restore-test script that runs DBCC CHECKDB.

## Database deployment

This phase adds `EmployeeDocuments`. Back up the database first, then apply `docs/phase22-schema.sql` to the target database. If you use EF migrations in your deployment process, create and review a migration instead of applying the SQL script; do not apply both. The current solution has no generated migration for this phase.

## Run locally with Docker

Set environment variables in the shell or deployment secret store (do not commit secrets):

- `MSSQL_SA_PASSWORD`: strong SQL Server password meeting SQL Server complexity requirements.
- `JWT_SIGNING_KEY`: random secret of at least 32 characters.
- `PUBLIC_APP_ORIGIN`: externally reachable HTTPS origin, e.g. `https://payroll.example.com`.
- Optional `WEB_PORT` (default 8080).

Then run `docker compose up --build -d`. SQL Server Developer edition is for development/testing only, not a production license. Terminate TLS at a trusted reverse proxy/load balancer; expose only the web tier publicly. Store SQL/JWT credentials in a secret manager.

## Backup and recovery

Example Windows PowerShell backup (Windows authentication):

```powershell
.\ops\backup-sqlserver.ps1 -Server 'localhost' -Database 'AshkanPayroll' -BackupDirectory 'D:\PayrollBackups'
```

Restore validation must target a separate test database: run `ops/restore-test-sqlserver.ps1` with the backup path and a disposable test database name. Retain backups off-host and encrypted, define RPO/RTO, monitor backup age, and periodically rehearse restore. The scripts do not configure SQL Agent schedules or cloud replication.

## Document storage operations

Back up the SQL database and document volume together. They are a consistency pair: a database row without its file (or a file without its row) requires reconciliation. Apply filesystem ACLs to the storage directory, encrypt disks/backups, and define retention/deletion policy with legal review. Antivirus/malware scanning, DLP, encryption-at-rest key management, employee self-service access, and document UI are not included. The API only accepts PDF/PNG/JPEG; do not widen the allow-list without content scanning.

## Important deployment notes

- Configure a strong JWT key, issuer, audience, connection string and CORS origins per environment.
- Review proxy forwarding and trusted network boundaries before relying on client IP rate-limit partitioning.
- Health endpoints disclose minimal operational status; keep readiness endpoint internal if required by policy.
- SQL Server schema script is additive and must be applied once.
- SignalR live updates, distributed tracing/metrics, automated vulnerability scanning, and a complete browser document-management UI remain future work.

## Validation status

Static source and archive checks only. The build environment used to assemble this deliverable does not have the .NET SDK; npm dependency installation in the previous phase timed out. Run `dotnet build AshkanPayroll.sln`, `npm install`, `npm run build`, API integration tests, and an end-to-end backup/restore rehearsal on the target Windows/SQL Server environment before production use.
