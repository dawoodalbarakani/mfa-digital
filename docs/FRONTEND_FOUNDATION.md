# Frontend foundation

## Stack
- Next.js App Router and React Server Components by default.
- TypeScript strict mode.
- Tailwind CSS v4 and shadcn/ui primitives.
- RTL-first Arabic shell with language switching and responsive navigation.
- Lucide icons and semantic HTML.

## Current state
The first dashboard is a visual prototype using synthetic, hard-coded preview data. It is not connected to authenticated operational records. The API currently authenticates with bearer tokens; do not store access or refresh tokens in localStorage. Before live integration, adopt a backend-for-frontend/session design with HttpOnly, Secure, SameSite cookies, CSRF protection, and a narrowly scoped server-side API client.

## UX requirements
- Responsive desktop, tablet, and mobile layouts.
- Clear prototype labeling and no official government identity.
- Visible status, empty search, and navigation states.
- Keyboard focus visibility and reduced-motion support.
- Arabic RTL default; English LTR alternate.
- API authorization remains authoritative; hidden UI controls are not a security boundary.

## Outbox worker
The API hosts a background polling service with configurable batch size and interval. Each row is claimed by transitioning Pending/RetryScheduled to Processing using the existing EF Core concurrency token. A five-minute processing lease is recorded; stale leases are recovered on a later poll. This is an optimistic-concurrency approach, not PostgreSQL SKIP LOCKED. Production-grade multi-instance throughput and crash recovery still require PostgreSQL integration tests before production use.
