# Architecture decisions

- The frontend is a separately deployable SPA/PWA and communicates with the backend through a versioned REST API (`/api/v1`).
- Domain contains business entities and does not depend on infrastructure.
- Application defines request/response contracts and use-case interfaces.
- Infrastructure owns EF Core and SQL Server persistence.
- API is the composition root and HTTP boundary.
- Locale and theme are presentation concerns. Persian is the default locale; English switches layout direction to LTR.
- Payroll calculations are intentionally not hard-coded in Phase 1. A future payroll engine should use effective-dated, jurisdiction-specific rules with auditable calculation snapshots.
