# MFA Digital

**Independent planning and software prototype — not an official government service.**

MFA Digital explores a secure, bilingual digital platform for diplomatic, consular, and citizen-facing workflows. It is an independent technical prototype created for planning and evaluation. It is not endorsed by, affiliated with, or operated by the Ministry of Foreign Affairs or any embassy or government authority.

## Project status
- Authorization: Planning only; no official mandate or production access is assumed.
- Backend: ASP.NET Core Web API on .NET 10.
- Database: PostgreSQL with Entity Framework Core + Npgsql.
- Frontend: Next.js App Router, React, TypeScript, Tailwind CSS v4, and shadcn/ui-compatible components.
- Architecture: Modular monolith with explicit module boundaries.
- Languages: Arabic RTL first; English support planned across the application.

## Repository structure
```text
docs/                  Product, architecture, security, roadmap
src/backend/           ASP.NET Core API
src/frontend/          Next.js operations console
tests/backend/         API tests
infra/                 Deployment and infrastructure configuration
```

## Local frontend development
1. Copy `src/frontend/.env.example` to `src/frontend/.env.local`.
2. Set `MFA_API_BASE_URL` to the ASP.NET Core API origin.
3. Run `npm install` and `npm run dev` from `src/frontend`.

## Important boundaries
- Use synthetic data only. Never commit real citizen, passport, visa, diplomatic, or consular records.
- Do not imply official status or launch public-facing government services without written authorization.
- Never commit credentials, private keys, production connection strings, personal data, or confidential government documents.
- The public repository is proprietary and all rights are reserved. Public visibility does not grant permission to reuse, modify, or redistribute the code.

## License
Proprietary — All Rights Reserved. See [LICENSE](LICENSE).
