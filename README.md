# MFA Digital

**Independent planning and software prototype — not an official government service.**

MFA Digital explores a secure, bilingual digital platform for diplomatic, consular, and citizen-facing workflows. It is an independent technical prototype created for planning and evaluation. It is not endorsed by, affiliated with, or operated by the Ministry of Foreign Affairs or any embassy or government authority.

## Project status

- Stage: Planning prototype with API modules and first web dashboard foundation
- Authorization: Planning only; no official mandate or production access is assumed
- Backend: ASP.NET Core 10 Web API, C# Minimal APIs
- Database: PostgreSQL through EF Core + Npgsql
- Frontend: Next.js App Router, TypeScript, Tailwind CSS v4, shadcn/ui
- Architecture: Modular monolith with explicit module boundaries
- Languages: Arabic (RTL default) and English

## Implemented areas

1. Identity, roles, organization hierarchy, and mission access controls
2. Bilingual service catalogue and synthetic service requests
3. Mission-scoped consular case workflows
4. Operational dashboard, SLA governance, and application audit events
5. Durable notification outbox, fake-only provider, bounded retries, and hosted worker with stale-lease recovery
6. Responsive bilingual operations dashboard preview using synthetic data

## Repository structure

- `docs/`: product, architecture, security, module, and frontend documentation
- `src/backend/MfaDigital.Api/`: ASP.NET Core API and modular endpoints
- `src/frontend/`: Next.js web application
- `tests/backend/`: API tests

## Local development

Backend: see `docker-compose.yml`, `.env.example`, and `src/backend/MfaDigital.Api`.

Frontend:

```bash
cd src/frontend
npm install
npm run dev
```

The frontend dashboard currently displays synthetic preview data and is not wired to live API records. No real citizen data, official integrations, or real email/SMS/push delivery are enabled.

## Important boundaries

- Do not use real citizen, passport, visa, diplomatic, or consular records in this repository or its demo environments.
- Do not imply official status, publish government branding, or launch public-facing government services without written authorization.
- Never commit credentials, private keys, production connection strings, personal data, or confidential government documents.
- The public repository is proprietary and all rights are reserved. Public visibility does not grant permission to reuse, modify, or redistribute the code.

## License

Proprietary — All Rights Reserved. See [LICENSE](LICENSE).
