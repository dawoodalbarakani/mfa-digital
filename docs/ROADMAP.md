# Delivery Roadmap

## Phase 0 — Planning baseline
- [x] Confirm independent planning-only status and repository settings.
- [x] Select ASP.NET Core Web API and PostgreSQL backend.
- [x] Create public repository with proprietary rights notice.
- [x] Record product scope, architecture, security boundaries, and roadmap.

## Phase 1 — Requirements and domain validation
- Validate actors, service journeys, case lifecycles, terminology, legal ownership, records obligations, and mission operating model.
- Produce PRD, domain glossary, context map, and prioritized acceptance criteria.
- Exit: scope and assumptions reviewed.

## Phase 2 — Engineering foundation
- [x] Scaffold ASP.NET Core API, PostgreSQL persistence, health checks, OpenAPI, and CI.
- Exit: reproducible local setup and green CI.

## Phase 3 — Identity and organization foundation
- [x] Implement authentication, role model, organization hierarchy, mission scope, and initial access controls.
- [x] Add mission-isolation tests.
- Remaining: MFA, recovery, comprehensive audit, refresh-token family replay detection, PostgreSQL integration tests.

## Phase 4 — Public portal and mission directory
- Planned: bilingual public content and mission directory using clearly marked sample data.

## Phase 5 — Service catalogue and citizen journey
- [x] Bilingual service catalogue.
- [x] Synthetic mission-scoped beneficiary profiles.
- [x] Service request submission, tracking number, queue filtering, and detail views.
- [x] Controlled lifecycle transitions with append-only status events.
- Remaining: document metadata/upload pipeline, applicant self-service, appointments, notifications, and richer workflow configuration.

## Phase 6 — Consular case management
- Planned: configurable queues, assignments, review steps, document requirements, and decision controls.

## Phase 7 — Operational administration and integrations
- Planned: dashboards, notification adapters, export controls, and integration test doubles. External production systems remain disabled absent authorization.

## Phase 8 — Security, resilience, and release readiness
- Planned: threat model, dependency/secret scanning, penetration-test plan, backup/restore drill, observability, load tests, accessibility audit, and deployment runbooks.

## Execution policy

Proceed sequentially. Each phase must have written acceptance criteria, tests appropriate to risk, documentation, and a review checkpoint. Destructive changes, real external integrations, handling real personal data, and production deployment require separate explicit approval and appropriate institutional authorization.
