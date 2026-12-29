# Frontend Operations Console

## Implemented foundation
- Next.js App Router, TypeScript, React, Tailwind CSS v4, and shadcn/ui-compatible primitives.
- Arabic RTL shell and responsive operations dashboard.
- Login is proxied server-side to the API; access and refresh tokens are stored in HttpOnly, SameSite=Strict cookies.
- Notification outbox list and manual fake-dispatch action are proxied through Next.js Route Handlers. The browser never receives the bearer token.
- Dashboard data is protected by API authorization; hiding UI controls is not an authorization boundary.

## Configuration
Set `MFA_API_BASE_URL` to the ASP.NET Core API origin. See `.env.example`. Production must use HTTPS so secure cookies are enforced.

## Design direction
- Deep navy surfaces and blue-gray borders for an operational workspace.
- Teal for primary actions; amber and rose for retry and failure states.
- Arabic-first typography stack with responsive navigation and horizontally scrollable tables on narrow screens.

## Prototype limitations
- No production deployment or government branding.
- Citizen self-service, appointments, document workflows, public content management, and user administration screens are not implemented yet.
- Refresh-token rotation exists in the API; frontend refresh handling and automatic expiry recovery are follow-up work.
- Dashboard metrics use the returned page for status breakdowns; only total is API-wide.
- No real email, SMS, push, or government integrations.
