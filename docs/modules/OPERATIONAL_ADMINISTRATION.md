# Operational administration API

This module exposes aggregate operational reporting and a constrained prototype export.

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

## Explicit limitations

- No export audit event is persisted yet; this must be implemented before real records are handled.
- No date, mission, or status filters are available in this first increment.
- No SLA calculations, notification delivery, or external integration is included.
- Prototype data must remain synthetic. The module is not an official government system.
