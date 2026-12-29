# Delivery Roadmap

## Phase 0 — Planning baseline
- [x] Confirm independent planning-only status and repository settings.
- [x] Select ASP.NET Core Web API and PostgreSQL persistence.
- [x] Create public repository with proprietary rights notice.
- [x] Record scope, architecture, security boundaries, and roadmap.

## Phase 1 — Requirements and domain validation
- Validate actors, service journeys, case lifecycles, terminology, legal ownership, records obligations, and mission operating model.
- Produce PRD, domain glossary, context map, and prioritized acceptance criteria.
- Exit: scope and assumptions reviewed.

## Phase 2 — Engineering foundation
- [x] ASP.NET Core API, PostgreSQL persistence, health checks, OpenAPI, and CI.

## Phase 3 — Identity and organization foundation
- [x] Authentication, role model, organization hierarchy, mission scope, and initial access controls.
- [x] Mission-isolation tests.
- Remaining: MFA, recovery, comprehensive audit, refresh-token family replay detection, PostgreSQL integration tests.

## Phase 4 — Public portal and mission directory
- Planned: bilingual public content and mission directory using clearly marked sample data.

## Phase 5 — Service catalogue and citizen journey
- [x] Bilingual service catalogue, synthetic beneficiary profiles, service requests, tracking, queues, and lifecycle events.
- Remaining: document storage pipeline, applicant self-service, appointments, notifications, and configurable service workflows.

## Phase 6 — Consular case management
- [x] One-to-one case opening from service requests, mission-scoped queues, assignment history, reviews, supervisor decisions, document metadata review, and activity history.
- Remaining: configurable document requirement catalogue, secure document storage/scanning, SLA management, and PostgreSQL integration tests.

## Phase 7 — Operational administration and integrations
- [x] Mission-scoped operational dashboard with service-request and consular-case status totals.
- [x] Role-restricted, PII-minimized CSV export for consular cases with a hard 500-row limit.
- [x] Append-only application-level audit events for SLA policy changes and successful CSV exports, with actor, action, target, mission, reason, timestamp, and correlation ID.
- [x] Configurable global and mission-specific consular-case SLA policies with at-risk/overdue monitoring and mission-scoped overview.
- [x] Durable notification outbox with idempotency keys, mission-scoped listing, bounded retry scheduling, delivery attempt history, and dead-letter state.
- [x] Fake notification provider only; no real email, SMS, push, or external integration is enabled.
- Remaining: worker scheduling/claim loop, provider integrations, database-enforced audit immutability/retention, and PostgreSQL integration/concurrency tests. External production systems remain disabled absent authorization.

## Phase 8 — Security, resilience, and release readiness
- Planned: threat model, dependency/secret scanning, penetration-test plan, backup/restore drill, observability, load tests, accessibility audit, and deployment runbooks.

## Execution policy
Proceed sequentially. Each phase requires acceptance criteria, risk-appropriate tests, documentation, and review. Destructive changes, real integrations, real personal data, and production deployment require separate explicit approval and institutional authorization.
