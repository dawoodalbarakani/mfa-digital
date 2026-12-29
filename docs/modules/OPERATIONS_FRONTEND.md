# Operations Frontend
## Routes
- `/dashboard`: operational home and module navigation.
- `/dashboard/missions` and `/dashboard/missions/{id}`: mission directory and detail.
- `/dashboard/requests` and `/dashboard/requests/{id}`: service request queue, detail, event history, and permitted status transitions.
- `/dashboard/cases` and `/dashboard/cases/{id}`: consular case queue, reviews, document metadata, and activity history.
- `/dashboard/notifications`: notification outbox console.
## API integration
Server components retrieve initial data directly from the configured API using the HttpOnly access cookie. Browser mutations use same-origin Next.js route handlers (BFF) and never expose access tokens to client JavaScript. API roles and mission scope remain authoritative.
## Data minimization
The request list and detail show synthetic beneficiary reference only, not beneficiary full names or contact details. Consular documents display metadata only. No file bytes are uploaded or served.
## Current limitations
- Mission directory is read-only in this phase; create/update/archive forms are not enabled.
- Request transitions are exposed only where backend workflow permits them; authorization and validation remain server-side.
- Case assignment, reviews, decisions, and document metadata mutation forms are not yet exposed.
- Pagination controls and server-side search/filter UI are follow-up work; current queues load up to 100 records.
- Browser E2E and visual regression testing remain required.
