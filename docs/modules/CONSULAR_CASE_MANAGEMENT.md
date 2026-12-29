# Consular Case Management

## Scope and safeguards
This is an independent planning prototype only. Use synthetic records; do not process real citizen or consular documents. It is not an official ministry system. The current document API stores metadata only and does not upload, store, scan, retrieve, or transmit file bytes.

## Capabilities
- Open one consular case per service request.
- Mission-scoped queues and case detail access.
- Assignment history; assignees must be enabled users explicitly assigned to the case's mission.
- Reviews with controlled outcomes and reviewer notes.
- Supervisor decisions (approve/reject) require a recorded review recommendation.
- Document metadata registration and review status for PDF/JPEG/PNG metadata, limited to 20 MB declared size.
- Case activity history records creation, assignment, review, document metadata/review, decision, and closure.

## API
| Method | Endpoint | Access |
|---|---|---|
| POST | `/api/v1/consular-cases` | Administrator, OrganizationManager, MissionOfficer; source request must be in accessible mission |
| GET | `/api/v1/consular-cases` | Authenticated; mission-scoped |
| GET | `/api/v1/consular-cases/{id}` | Authenticated; mission-scoped |
| POST | `/{id}/assignments` | Administrator, OrganizationManager |
| POST | `/{id}/reviews` | Administrator, OrganizationManager, assigned MissionOfficer |
| POST | `/{id}/decisions` | Administrator, OrganizationManager; review recommendation required |
| POST | `/{id}/documents` | Administrator, OrganizationManager, MissionOfficer; mission-scoped |
| POST | `/{id}/documents/{documentId}/review` | Administrator, OrganizationManager, MissionOfficer; mission-scoped |
| POST | `/{id}/close` | Administrator, OrganizationManager |

## Lifecycle
Open → Assigned → InReview → AwaitingDocuments → InReview → Approved/Rejected → Closed. Reviews can repeat while in review. Decisions are restricted to supervisors and require at least one recommendation. Closed cases are terminal.

## Persistence
Apply scripts in order: 001 organization/missions, 002 identity/access, 003 citizen services, 004 consular case management. SQL is a manually maintained PostgreSQL script, not an EF-generated migration.

## Production blockers
No document binaries or storage integration; no malware scanning, encryption/key management, retention, legal hold, OCR, applicant notifications, configurable requirements catalogue, SLA timers, or comprehensive immutable audit export. Do not add file upload until an approved storage/security design is in place. PostgreSQL integration tests, threat modelling, privacy impact assessment, institutional approval, and operational runbooks remain required.
