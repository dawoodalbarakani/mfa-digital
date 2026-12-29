# MFA Digital Web

Next.js App Router + TypeScript + shadcn/ui foundation for the independent planning prototype.

## Local development

```bash
npm install
npm run dev
```

## Quality checks

```bash
npm run lint
npm run typecheck
npm run build
```

The dashboard currently uses clearly synthetic preview data. API-backed screens must use the authenticated API contract; do not place bearer or refresh tokens in localStorage. The API is ASP.NET Core 10 with PostgreSQL / EF Core / Npgsql.
