# MFA Digital

**Independent planning and software prototype — not an official government service.**

MFA Digital explores a secure, bilingual digital platform for diplomatic, consular, and citizen-facing workflows. It is an independent technical prototype created for planning and evaluation. It is not endorsed by, affiliated with, or operated by the Ministry of Foreign Affairs or any embassy or government authority.

## Project status

- Stage: Planning and repository foundation
- Authorization: Planning only; no official mandate or production access is assumed
- Backend: ASP.NET Core Web API (C#)
- Database: PostgreSQL
- Data access: Entity Framework Core + Npgsql
- Frontend direction: Next.js, TypeScript, shadcn/ui
- Architecture: Modular monolith with explicit module boundaries
- Languages: Arabic (RTL) and English

## Scope at a glance

1. Public information portal and announcements
2. Directory of diplomatic missions and consular contacts (prototype data only)
3. Citizen-facing service catalogue, appointment requests, and case tracking
4. Consular case-management workflows and approvals
5. Ministry and mission administration, role-based access, audit, and reporting
6. Integration boundaries for identity, payments, notifications, and external registries

## Repository structure (planned)

```text
docs/                  Product, architecture, security, roadmap
src/
  backend/             ASP.NET Core solution and modular API
  frontend/            Next.js application
  building-blocks/     Shared contracts only when justified
tests/
  backend/             Unit and integration tests
  frontend/            UI and end-to-end tests
infra/                 Local development and deployment configuration
```

## Important boundaries

- Do not use real citizen, passport, visa, diplomatic, or consular records in this repository or its demo environments.
- Do not imply official status, publish government branding, or launch public-facing government services without written authorization.
- Never commit credentials, private keys, production connection strings, personal data, or confidential government documents.
- The public repository is proprietary and all rights are reserved. Public visibility does not grant permission to reuse, modify, or redistribute the code.

## Getting started

Implementation has not started yet. See [Product Scope](docs/PRODUCT_SCOPE.md), [Architecture](docs/ARCHITECTURE.md), [Roadmap](docs/ROADMAP.md), and [Security](docs/SECURITY.md) for the approved planning baseline.

## License

Proprietary — All Rights Reserved. See [LICENSE](LICENSE).