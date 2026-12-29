# Citizen & Service Request Management

## Scope

This module is a planning prototype. Use synthetic test data only; it is not an official government service and must not be used to process real citizen records. No external identity, payment, appointment, notification, or government integrations are enabled.

## Capabilities

- Bilingual service catalogue with administrator-managed service definitions.
- Mission-scoped beneficiary profiles with synthetic reference codes and minimal contact fields.
- Service request submission linked to an active service, beneficiary, and active mission.
- Mission-scoped request queues and detail access.
- Append-only status event history for request submission and workflow transitions.
- Pagination and status filtering for request queues.

## API

| Method | Endpoint | Access |
|---|---|---|
| GET | `/api/v1/services` | Anonymous; active services only |
| POST | `/api/v1/services` | Administrator, OrganizationManager |
| POST | `/api/v1/beneficiaries` | Administrator, OrganizationManager, MissionOfficer; mission scope enforced |
| GET | `/api/v1/beneficiaries/{id}` | Authenticated; mission scope enforced |
| POST | `/api/v1/service-requests` | Administrator, OrganizationManager, MissionOfficer; mission scope enforced |
| GET | `/api/v1/service-requests` | Authenticated; only assigned missions unless privileged |
| GET | `/api/v1/service-requests/{id}` | Authenticated; mission scope enforced |
| POST | `/api/v1/service-requests/{id}/transitions` | Administrator, OrganizationManager, MissionOfficer; mission scope enforced |

## Request lifecycle

- Submitted → UnderReview or Cancelled
- UnderReview → AwaitingDocuments, Approved, Rejected, or Cancelled
- AwaitingDocuments → UnderReview or Cancelled
- Approved → Completed
- Rejected, Completed, and Cancelled are terminal.

Every accepted transition creates a timestamped event with actor ID and optional note. Event rows are append-only through the API; no update/delete endpoint is exposed.

## Data model

- `service_definitions`: bilingual catalogue records and active flag.
- `beneficiary_profiles`: synthetic beneficiary profile, unique reference within a mission.
- `service_requests`: tracking number, service, beneficiary, mission, status, creator, and timestamps.
- `service_request_events`: transition audit trail.

Apply SQL scripts in order: `001_organization_and_missions.sql`, `002_identity_access.sql`, then `003_citizen_services.sql`.

## Security and limitations

- Mission officers can only access records in their `mission_id` JWT claims.
- Administrator and OrganizationManager can access all missions.
- A beneficiary must belong to the same mission selected for its request.
- The service catalogue is public and contains descriptive information only.
- The current prototype does not implement document upload/storage, applicant self-service accounts, email/phone verification, appointment scheduling, payments, comprehensive audit logging, or production retention/deletion policies.
- Before real personal data is considered, complete a privacy impact assessment, data minimization review, retention schedule, access audit, secure document pipeline, and institutional authorization.
