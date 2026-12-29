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
- [x] Case opening, mission-scoped queues, assignment, reviews, decisions, document metadata review, and activity history.
- Remaining: configurable document requirements, secure storage/scanning, SLA management, and PostgreSQL integration tests.

## Phase 7 — Operational administration and integrations
- [x] Operational dashboard API, audit trail, SLA policies, and durable notification outbox.
- [x] Fake-only delivery provider and bounded retry state machine.
- [x] Initial Next.js Arabic RTL operations console with BFF authentication and outbox management.
- Remaining: automatic worker scheduling/claim loop, PostgreSQL concurrency integration tests, analytics aggregation, and provider integrations (disabled).

## Phase 8 — Security, resilience, and release readiness
- Planned: threat model, dependency/secret scanning, penetration-test plan, backup/restore drill, observability, load tests, accessibility audit, and deployment runbooks.

## Execution policy
Proceed sequentially. Each phase requires acceptance criteria, risk-appropriate tests, documentation, and review. Destructive changes, real integrations, real personal data, and production deployment require separate explicit approval and institutional authorization.
