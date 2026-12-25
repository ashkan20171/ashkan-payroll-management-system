# Phase 16 — Payslip documents and employee acknowledgement

## Delivered
- `PaySlipDocument` metadata entity linked one-to-one to a payroll line.
- Idempotent issuance endpoint for payroll runs in Approved, Paid, or Closed state.
- Unique document number and SHA-256 content fingerprint calculated from payroll line values and item snapshot at issuance.
- Scoped document listing for HR/payroll/viewer roles; non-privileged authenticated users see only a payslip whose employee email matches their identity email.
- Payslip detail endpoint with employee, period, payroll totals, and itemized earnings/deductions.
- Employee-only acknowledgement or dispute endpoint, with optional comment and audit log entry.
- React workspace under **Management → Payslips** with issue, view, print/save-as-PDF, acknowledge and dispute workflows.
- Print stylesheet designed to omit interactive controls from the printed document.

## Database deployment
Run `docs/phase16-schema.sql` against the existing SQL Server database after taking a backup. The EF Core model also includes the new entity; the SQL script is provided as a deployment fallback for this project series.

## Important scope and security notes
- The application generates a print-ready payslip view; the browser's Print → Save as PDF creates the PDF. This phase does **not** create or retain a binary PDF file on the server.
- `ContentHash` is a tamper-evidence fingerprint of the payroll snapshot used at issuance. It is not a digital signature, qualified electronic signature, trusted timestamp, or legal certification. The application does not currently verify the fingerprint against a signed external key.
- Acknowledgement records receipt or a dispute; it is not legal acceptance of the amounts.
- The current authentication model has no explicit User-to-Employee foreign key. Employee self-service is matched by identity email and employee email; deployments should provision and verify matching email addresses.
- HR/Payroll/Viewer access is still bounded by `DepartmentScope`; non-privileged users can access only their own email-matched payslip.
- Email delivery, external document storage, server-side PDF rendering, cryptographic signatures, and notification retry queues are not included.

## Validation
- ZIP integrity and required file presence checked after packaging.
- Node.js is available, but npm dependencies were not installed in this environment; production build and UI tests remain unverified.
- .NET SDK is not installed in this environment; backend build and SQL Server integration tests remain unverified.
