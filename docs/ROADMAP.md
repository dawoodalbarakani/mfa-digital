# Delivery Roadmap

## Phase 0 — Planning baseline (current)
- [x] Confirm independent planning-only status and repository settings.
- [x] Select ASP.NET Core Web API and PostgreSQL backend.
- [x] Create public repository with proprietary rights notice.
- [x] Record product scope, architecture, security boundaries, and roadmap.

## Phase 1 — Requirements and domain validation
- Validate actors, service journeys, case lifecycles, terminology, legal ownership, records obligations, and mission operating model.
- Produce PRD, domain glossary, context map, and prioritized acceptance criteria.
- Exit: scope and workflows reviewed; assumptions explicitly marked.

## Phase 2 — Engineering foundation
- Scaffold ASP.NET Core solution, frontend workspace, PostgreSQL local development environment, migrations, configuration, health checks, and OpenAPI.
- Establish CI build, formatting, static analysis, unit tests, and integration tests.
- Exit: reproducible local setup and green CI.

## Phase 3 — Identity and organization foundation
- Implement authentication, MFA-ready configuration, role/permission model, organization hierarchy, mission scope, and audit events.
- Prove cross-mission isolation with integration tests.
- Exit: authorization tests demonstrate deny-by-default behavior.

## Phase 4 — Public portal and mission directory
- Implement bilingual content management and public mission directory using clearly marked sample data.
- Exit: responsive accessible public prototype; no misleading official content.

## Phase 5 — Service catalogue and citizen journey
- Implement service information, appointment request prototype, applicant workspace, and status tracking using synthetic data.
- Exit: end-to-end prototype flow with privacy and abuse controls.

## Phase 6 — Consular case management
- Implement configurable case workflows, queues, assignments, reviews, document metadata, and decision audit.
- Exit: workflow tests and role-based access tests pass.

## Phase 7 — Operational administration and integrations
- Add operational dashboards, notifications adapters, export controls, and integration test doubles.
- Exit: adapters are documented; external production systems remain disabled absent authorization.

## Phase 8 — Security, resilience, and release readiness
- Threat model, dependency and secret scanning, penetration-test plan, backup/restore drill, observability, load tests, accessibility audit, and deployment runbooks.
- Exit: all release gates satisfied and formal authorization obtained before any official deployment.

## Execution policy

Proceed sequentially. Each phase must have written acceptance criteria, tests appropriate to risk, documentation, and a review checkpoint. Destructive changes, real external integrations, handling real personal data, and production deployment require separate explicit approval and appropriate institutional authorization.
