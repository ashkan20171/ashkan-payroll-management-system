# Phase 23 — Employee Documents & Real-time Notifications

## Delivered

### Employee documents
- Replaced the previous documents navigation target (which opened payslips) with a dedicated employee document workspace.
- Select an employee, upload PDF/PNG/JPEG files, assign a category, add an optional description, review metadata, and download the original file.
- Uploads use authenticated multipart requests; downloads use the bearer token and a Blob URL rather than exposing a public storage URL.
- Existing API validation remains authoritative: SystemAdmin/HR role, employee department scope, 10 MB limit, MIME/extension/signature checks, randomized storage filename, SHA-256 metadata, and audit event.

### Real-time notifications
- Added authenticated `/hubs/notifications` SignalR hub.
- JWT bearer tokens are accepted from the `access_token` query parameter only for the notification hub path.
- Connections are grouped by authenticated user ID; clients cannot choose another user's group.
- Notification read-state changes are broadcast to that user's connected clients.
- React notification workspace reconnects automatically and refreshes its REST data when a realtime event arrives. REST remains the fallback.

## Configuration
- Frontend SignalR URL is derived from `VITE_API_BASE_URL`; if unset it uses the local API default `https://localhost:7001/api/v1` and removes the `/api/v1` suffix for the hub URL.
- Ensure the API CORS origins include the deployed frontend origin.
- In production, use HTTPS/WSS, protect JWTs, configure trusted origins, and place employee document storage on a persistent private volume with restrictive filesystem permissions and backups.
- Do not expose `App_Data/employee-documents` through Nginx or static-file middleware.

## Verification and limitations
- Automated build and test commands must be run in an environment with the .NET 8 SDK and Node dependencies installed.
- SignalR currently broadcasts notification read-state changes. Creation events must be published by each notification-producing workflow when those workflows are refactored to use a shared notification publisher; this phase does not claim every notification source is push-enabled.
- Antivirus/malware scanning, document retention policies, encryption-at-rest key management, and document deletion/versioning workflows are not included.
- Employee document access remains restricted by existing backend roles and department scope; the frontend is not a security boundary.

## Recommended verification commands (Windows PowerShell)

```powershell
cd frontend
npm install
npm run build
npm test
cd ..\backend
 dotnet restore ..\AshkanPayroll.sln
 dotnet build ..\AshkanPayroll.sln -c Release
```

Then sign in with a user in the SystemAdmin or HR role, upload a small test document for an employee in the user's department scope, verify the document list and authenticated download, and test that a user outside the allowed scope receives HTTP 403. Open the same account in two browser sessions to verify read-state SignalR updates. Finally verify `/health/live` and `/health/ready` behind the intended reverse proxy.
