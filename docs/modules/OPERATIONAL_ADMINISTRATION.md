# Operational administration API

This module exposes aggregate operational reporting, a constrained prototype export, SLA policy management, and operational audit queries.

## Dashboard

- `GET /api/v1/operations/dashboard`
- Requires authentication.
- Returns aggregate counts for service requests and consular cases, grouped by workflow status.
- `Administrator` and `OrganizationManager` can view all missions.
- Other authenticated roles are restricted to mission IDs in their `mission_id` claims. A user without mission claims receives empty aggregates.
- Response includes a UTC generation timestamp. This is a live aggregate, not a historical snapshot.

## Consular case export

- `GET /api/v1/operations/exports/consular-cases`
- Restricted to `Administrator` and `OrganizationManager`.
- CSV fields: case number, mission ID, case type, status, created timestamp, updated timestamp.
- Hard limit: 500 rows; larger result sets return HTTP 413.
- CSV values are quoted and embedded quotes are escaped.
- Beneficiary identifiers, names, contact details, documents, and free-text notes are excluded.
- Successful exports persist a `ConsularCasesExported` audit event.

## SLA policies and monitoring

- `GET /api/v1/operations/sla/policies` — Administrator and OrganizationManager.
- `POST /api/v1/operations/sla/policies` — create/update global policy or mission override.
- Target duration: 1-8760 hours. Warning threshold: 1-99 percent of target duration.
- Every policy write requires a reason (1-500 characters) and records the actor, action, policy ID, mission scope, UTC timestamp, and request correlation ID.
- A mission-specific enabled policy overrides the global enabled policy. If neither applies, cases are counted as unconfigured.
- `GET /api/v1/operations/sla/overview` — authenticated; MissionOfficer and other non-manager roles are restricted to mission claims.
- Cases are classified as `OnTrack`, `AtRisk`, or `Overdue`; closed cases are excluded. The response includes at most 100 soonest-due cases plus aggregate counts.
- Due dates are calculated from case creation time using the currently applicable policy. Updating a policy can therefore change due dates for existing open cases.

## Audit events

- `GET /api/v1/operations/audit/events` — Administrator and OrganizationManager only.
- Supports optional `missionId`, `action`, `page`, and `pageSize` (maximum 100).
- Records actor, action, entity type/ID, optional mission, reason, correlation ID, and UTC occurrence time.
- Audit records are append-only through the current application API; there are no update/delete endpoints.
- This is not tamper-proof or WORM storage. Database administrators can still alter records; database-level immutability, retention, and external archival are future controls.

## Database setup

Apply SQL scripts in order: 001 identity/organization, 002 identity access, 003 citizen services, 004 consular case management, 005 operational governance, then 006 notification outbox.

## Explicit limitations

- No notifications are sent and no external integrations are configured.
- No date-range or status filters are available for SLA monitoring or exports.
- All prototype data must remain synthetic. This is not an official government system.


## Notification outbox

- `POST /api/v1/operations/notifications/outbox` — Administrator and OrganizationManager; validates the event type, channel, idempotency key, and JSON payload before persisting a Pending message.
- `GET /api/v1/operations/notifications/outbox` — authenticated; MissionOfficer and other mission-scoped roles see only messages for their `mission_id` claims. Payload bodies are never returned.
- `POST /api/v1/operations/notifications/outbox/{id}/dispatch` — Administrator and OrganizationManager; invokes the fake provider only.
- Supported events: ServiceRequestCreated, ConsularCaseAssigned, ConsularCaseStatusChanged, SlaAtRisk, SlaOverdue. Supported channels: Email, Sms, Push.
- Idempotency keys are globally unique. Repeating a key with the same event, mission, channel, and payload returns the existing message; conflicting content returns HTTP 409.
- Delivery attempts are persisted separately. Failed attempts schedule exponential backoff (1, 2, 4, 8 minutes, capped at 60); after five attempts the message enters DeadLetter.
- The current implementation exposes explicit dispatch for controlled testing. A continuously running worker, PostgreSQL-specific row claiming, and production provider adapters are not included.
- The fake provider accepts without making network requests. Do not place personal or confidential data in the payload.
