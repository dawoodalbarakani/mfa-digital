# MFA Digital Web

Next.js App Router + TypeScript + Tailwind CSS v4 + shadcn/ui foundation for the independent planning prototype.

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

The dashboard uses clearly synthetic preview data and is not connected to authenticated operational records. The API uses bearer authentication; do not place access or refresh tokens in localStorage. Before live integration, adopt a reviewed backend-for-frontend session design with HttpOnly, Secure, SameSite cookies and CSRF protection.
