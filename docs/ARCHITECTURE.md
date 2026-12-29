# Architecture Decision Baseline

## 1. Architectural style

Start with a **modular monolith**. Deploy one ASP.NET Core application initially, but keep domain modules separated by explicit contracts and dependency rules. Extract services only when independently scaling, deployment, ownership, or security boundaries justify the operational cost.

## 2. Technology baseline

| Concern | Decision |
|---|---|
| API | ASP.NET Core Web API, C# |
| Runtime | Current supported .NET LTS at implementation time |
| Database | PostgreSQL |
| ORM/provider | Entity Framework Core + Npgsql |
| API contract | OpenAPI |
| Frontend | Next.js + TypeScript + shadcn/ui |
| Authentication | ASP.NET Core Identity; secure cookie/session approach for browser clients; MFA capability |
| Background work | Hosted services initially; durable queue only when workload requires it |
| Object storage | Private S3-compatible storage adapter |
| Delivery | Docker and GitHub Actions |

Versions must be checked against current vendor support before scaffolding. Avoid adding infrastructure that is not required by an implemented use case.

## 3. Proposed solution layout

```text
src/backend/
  MfaDigital.Api/                 HTTP composition, middleware, OpenAPI
  Modules/
    IdentityAccess/
    Organization/
    PublicContent/
    MissionsDirectory/
    ServiceCatalogue/
    Appointments/
    ConsularCases/
    Documents/
    Notifications/
    Audit/
    Reporting/
  Shared/                          Minimal cross-cutting primitives
src/frontend/
tests/backend/
infra/
docs/
```

The initial implementation may combine modules into fewer projects if that reduces build and dependency complexity. Each module owns its domain model, application logic, persistence mappings, and public contracts. Avoid a generic repository abstraction over EF Core without a demonstrated need.

## 4. Domain boundaries

- IdentityAccess: users, authentication, MFA, roles, permissions, sessions.
- Organization: ministry-level organization, missions, offices, organizational relationships.
- PublicContent: pages, announcements, editorial approvals, publication state.
- MissionsDirectory: public-facing mission information and contact metadata.
- ServiceCatalogue: service definitions, guidance, required-document metadata, eligibility disclaimers.
- Appointments: appointment requests, availability rules, cancellation, and attendance states.
- ConsularCases: case lifecycle, assignment, review, decisions, and internal notes.
- Documents: private object metadata, upload authorization, malware-scanning integration boundary, retention metadata.
- Notifications: email/SMS/provider adapters and delivery state.
- Audit: append-only security and business audit events.
- Reporting: read models and aggregate operational metrics.

## 5. Multi-mission / tenant isolation

Model organizational scope explicitly. Every mission-scoped record must carry a server-assigned organizational scope; clients must never choose or override the effective scope merely by sending an ID. Resolve the caller's allowed scopes from authenticated claims and database relationships, then enforce authorization in application handlers and persistence access.

Initial candidate: shared PostgreSQL database with shared schema and explicit `OrganizationUnitId` / `MissionId` on scoped rows. Add PostgreSQL Row-Level Security only after a tested connection-context strategy is implemented. EF Core query filters are defense-in-depth, not the sole authorization boundary. Test cross-mission read, update, search, export, and attachment access denial.

## 6. API conventions

- Version public API routes (for example `/api/v1`).
- Use DTOs rather than exposing EF entities.
- Validate all untrusted input; use consistent Problem Details errors.
- Apply pagination, filtering allowlists, request-size limits, and rate limits.
- Use idempotency keys for retryable operations that create consequential records.
- Keep OpenAPI contracts and authorization requirements current.

## 7. Data and persistence

- PostgreSQL is the system of record.
- Use EF Core migrations with reviewed, repeatable migration scripts.
- Use `timestamptz` for instants; store user/mission time-zone identifiers separately where local scheduling matters.
- Use database constraints for referential and row-level invariants.
- Use JSONB only for genuinely variable metadata, not core relational entities.
- Encrypt transport and sensitive data at rest using managed infrastructure controls; application-level field encryption requires a documented key-management design.
- Define retention, archival, deletion, backup, and restore policies before any real personal data is introduced.

## 8. Security baseline

- Least privilege, deny-by-default authorization, MFA for privileged roles.
- Secure cookies, CSRF protection where cookie authentication is used, strict CORS, CSP, HSTS, and TLS.
- Secrets only in managed secret stores or CI secrets; never in Git.
- Audit privileged access, authorization failures, workflow decisions, exports, and document access without logging sensitive payloads.
- Threat-model account takeover, cross-mission data leakage, malicious uploads, IDOR, privilege escalation, and insider misuse.

## 9. Integration strategy

Use typed adapters and explicit contracts for future identity, payment, SMS/email, document scanning, civil registry, and passport-related integrations. Keep external systems disabled in prototype mode. No integration should be activated without an approved owner, legal basis, test environment, and security review.
