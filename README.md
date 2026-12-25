# Ashkan Payroll Management System

**A Bilingual Enterprise Payroll & Human Resources Management Platform**

Ashkan Payroll is a modern, modular payroll and HR management platform designed to streamline employee administration, attendance tracking, leave management, payroll operations, approval workflows, and financial reporting.

The project is built with a modern web frontend and a scalable .NET backend, with an emphasis on maintainable architecture, security, localization, and enterprise-oriented workflows.

> **Project status:** Active development — production readiness and end-to-end validation are ongoing.

---

## Overview

Ashkan Payroll aims to provide organizations with a centralized platform for managing the employee lifecycle and payroll operations.

The application supports Persian and English interfaces, right-to-left and left-to-right layouts, light and dark themes, and a modular backend architecture.

### Key Capabilities

- **Employee Management** — Employee profiles, departments, contracts, and organizational information.
- **Attendance Management** — Attendance records, working hours, and employee time tracking.
- **Leave Management** — Leave requests, review, and approval workflows.
- **Payroll Processing** — Payroll runs, earnings, deductions, configurable components, and payroll calculations.
- **Approval Workflows** — Multi-stage payroll approval and audit tracking.
- **Employee Documents** — Secure document upload and access-controlled downloads.
- **Notifications** — Notification management with real-time capabilities through SignalR.
- **Management Dashboards** — HR and financial overview with currency-aware summaries.
- **Access Control** — Role-based authorization and department-level access restrictions.
- **Reporting & Exports** — Payroll summaries, payslip workflows, and data exports.
- **Progressive Web App Foundation** — Web application prepared for PWA capabilities.

---

## Technology Stack

| Layer | Technologies |
|---|---|
| Frontend | React, TypeScript, Vite |
| Backend | ASP.NET Core Web API, .NET 8 |
| Database | Microsoft SQL Server |
| Data Access | Entity Framework Core |
| Authentication | ASP.NET Core Identity, JWT |
| Real-time Communication | SignalR |
| Deployment | Docker, Docker Compose, Nginx |
| Frontend Architecture | Modular components and API services |
| Localization | Persian / English, RTL / LTR |

---

## Architecture

The solution follows a modular, layered backend structure to separate business rules, application logic, infrastructure concerns, and API delivery.

```text
AshkanPayroll/
├── frontend/
│   ├── src/
│   │   ├── app/
│   │   ├── components/
│   │   ├── services/
│   │   └── styles/
│   └── public/
│
├── backend/
│   └── src/
│       └── AshkanPayroll.Api/
│           ├── Controllers/
│           ├── Domain/
│           ├── Application/
│           ├── Infrastructure/
│           └── ...
│
├── docs/
├── docker-compose.yml
└── README.md
```

*The repository structure may evolve as the application continues to develop.*

---

## Localization & User Experience

Ashkan Payroll is designed for multilingual business environments.

- Persian and English language support
- RTL layout for Persian
- LTR layout for English
- Jalali calendar support for Persian UI
- Gregorian calendar support for English UI
- Light and dark themes
- Responsive dashboard and operational workspaces

---

## Security & Engineering

Security and maintainability are important design considerations.

- JWT-based authentication
- Role-based authorization
- Department-scoped access controls
- Audit logging for important operations
- Protected employee document access
- File type and size validation
- Health and readiness endpoints
- Rate limiting and security headers
- Environment-based configuration for deployment

Security controls and deployment settings require environment-specific verification before production use.

---

## Getting Started

### Prerequisites

- Node.js (LTS)
- npm
- .NET 8 SDK
- Microsoft SQL Server
- Visual Studio 2022 or Visual Studio Code
- Docker Desktop (optional)

### 1. Clone the Repository

```bash
git clone https://github.com/YOUR_USERNAME/ashkan-payroll-management-system.git
cd ashkan-payroll-management-system
```

### 2. Configure the Backend

Configure the database connection and authentication secrets using .NET User Secrets or environment variables.

Example:

```bash
cd backend/src/AshkanPayroll.Api

dotnet user-secrets init

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING"
dotnet user-secrets set "Jwt:Key" "YOUR_SECURE_SECRET_KEY"
```

Use strong secrets and never commit credentials to source control.

### 3. Run the Backend

```bash
dotnet restore
dotnet run
```

### 4. Run the Frontend

Open another terminal:

```bash
cd frontend
npm install
npm run dev
```

The development server URL is displayed in the terminal after startup.

> Database migrations, required configuration keys, and deployment-specific settings should be reviewed in the project documentation before running the application.

---

## Configuration & Compliance

Payroll calculations are designed around configurable components and rules.

Taxation, social insurance, statutory deductions, overtime, and other legal requirements vary by jurisdiction. The application should be configured and validated against the applicable country's legislation before being used for real payroll processing.

No country-specific legal compliance is implied by the generic payroll engine.

---

## Development Roadmap

- [x] Employee and department management foundation
- [x] Authentication and role-based access control foundation
- [x] Attendance and leave management
- [x] Payroll calculation foundation
- [x] Payroll approval workflows
- [x] HR and financial management dashboards
- [x] Employee document management foundation
- [x] Real-time notification infrastructure
- [x] Docker and operational readiness foundations
- [ ] Complete automated frontend and backend test coverage
- [ ] Full end-to-end security and authorization testing
- [ ] Production deployment validation
- [ ] Jurisdiction-specific payroll compliance validation
- [ ] Advanced reporting and document lifecycle improvements

---

## Engineering Principles

The project emphasizes:

- Clean Code and separation of concerns
- Modular and maintainable architecture
- Secure-by-design development
- Reusable frontend components
- API-driven application design
- Responsive and accessible user experience
- Internationalization and localization
- Transparent documentation and incremental delivery

---

## Future Improvements

Potential improvements include:

- Comprehensive automated testing with CI pipelines
- Advanced payroll analytics
- Enhanced audit and compliance reporting
- Document retention and lifecycle policies
- Observability and centralized logging
- Production-grade deployment automation

---

## Author & Project

**Project:** Ashkan Payroll Management System  
**Category:** Enterprise Software / HRM / Payroll  
**Backend:** ASP.NET Core Web API  
**Frontend:** React + TypeScript  
**Database:** Microsoft SQL Server

---

## Disclaimer

Ashkan Payroll is an actively developed software project. Features, integrations, security controls, and deployment workflows should be tested in the target environment before production use.

Payroll and tax calculations must be reviewed against the applicable local laws and regulations.

---

*Built with a focus on maintainable software engineering, enterprise workflows, and modern web development.*
