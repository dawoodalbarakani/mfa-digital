# Delivery Roadmap

## Phase 0 — Planning baseline
- [x] Confirm independent planning-only status and repository settings.
- [x] Select ASP.NET Core Web API and PostgreSQL persistence.
- [x] Create public repository with proprietary rights notice.
- [x] Record scope, architecture, security boundaries, and roadmap.

## Phase 1 — Requirements and domain validation
- Validate actors, service journeys, case lifecycles, terminology, legal ownership, records obligations, and mission operating model.
- Produce PRD, domain glossary, context map, and prioritized acceptance criteria.

## Phase 2 — Engineering foundation
- [x] ASP.NET Core API, PostgreSQL persistence, health checks, OpenAPI, and CI.

## Phase 3 — Identity and organization foundation
- [x] Authentication, role model, organization hierarchy, mission scope, and initial access controls.
- Remaining: MFA, recovery, comprehensive audit, refresh-token family replay detection, PostgreSQL integration tests.

## Phase 4 — Public portal and mission directory
- Planned: bilingual public content and mission directory using clearly marked sample data.

## Phase 5 — Service catalogue and citizen journey
- [x] Bilingual catalogue, synthetic beneficiary profiles, service requests, tracking, queues, and lifecycle events.
- Remaining: document storage pipeline, applicant self-service, appointments, and configurable workflows.

## Phase 6 — Consular case management
- [x] Case opening, mission-scoped queues, assignment, reviews, decisions, document metadata review, and activity history.
- Remaining: configurable document requirements, secure storage/scanning, and PostgreSQL integration tests.

## Phase 7 — Operational administration and integrations
- [x] Operational dashboard API, audit trail, SLA policies, and durable notification outbox.
- [x] Fake-only provider and bounded retry state machine.
- [x] Next.js Arabic RTL operations console with server-side BFF authentication.
- [x] Opt-in PostgreSQL worker using row-level claims and stale-processing recovery.
- Remaining: PostgreSQL concurrency/crash-recovery integration tests, analytics aggregation, and approved provider adapters.

## Phase 8 — Security, resilience, and release readiness
- Planned: threat model, dependency/secret scanning, penetration-test plan, backup/restore drill, observability, load tests, accessibility audit, and deployment runbooks.

## Execution policy
Proceed sequentially. Each phase requires acceptance criteria, risk-appropriate tests, and review. Destructive changes, real personal data, external integrations, and production deployment require separate explicit approval and institutional authorization.
