# Phase 17 — Employee portal notifications and email notices

## Delivered
- Personal notification API: list, mark one read, mark all read. Every query is scoped to the authenticated Identity user ID.
- Issuing payslips creates an in-app notification for employees whose Identity account email matches their employee record email.
- React notifications workspace in Persian/English with read state and timestamps.
- Payslip detail page can request a generic email notice. The email contains no salary amounts or PDF attachment; it directs the recipient to sign in and view the payslip securely.
- Email credentials are read from configuration, not source code. Audit event is written after successful SMTP delivery.

## Database
Run `docs/phase17-schema.sql` once against the existing SQL Server database after backup. It creates `EmployeeNotifications`.

## SMTP configuration
Set these environment variables on the API host (PowerShell example):

```powershell
$env:Email__Host = "smtp.example.com"
$env:Email__Port = "587"
$env:Email__EnableSsl = "true"
$env:Email__From = "payroll@example.com"
$env:Email__Username = "smtp-user"
$env:Email__Password = "use-a-secret-from-your-secret-manager"
```

Do not commit real SMTP credentials. If SMTP Host or From is absent, email-notice returns a configuration conflict rather than pretending delivery succeeded. The endpoint sends a notification-only email, not the payslip itself.

## Security and boundaries
- Notification list and read endpoints only operate on the authenticated user's own notifications.
- Email notices are allowed only when the caller can read the payslip through the existing employee/department authorization check.
- Email recipient is always taken from the employee record; clients cannot supply an arbitrary recipient.
- SMTP success means the configured SMTP server accepted the message, not that the recipient opened or received it.
- No PDF is attached and no permanent document storage was added in this phase.
- Existing payslip list/detail and acknowledgement controls continue to form the employee payslip portal.

## Validation status
- ZIP integrity and key source presence were checked.
- Full `dotnet build` and `npm run build` were not run in this environment. Validate with .NET 8 SDK and `npm ci && npm run build` on the target machine.
