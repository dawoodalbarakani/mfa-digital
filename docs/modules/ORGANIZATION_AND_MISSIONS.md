# Organization & Missions Module

## Purpose and boundary

This module maintains the prototype's organizational hierarchy and its mission directory. It is a planning-only capability and does not assert that any listed unit or mission is an officially recognized government entity. Only synthetic sample records may be used.

## Data model

- **OrganizationUnit**: stable ID, unique code, Arabic and English names, type, optional parent, active/archived status, and UTC timestamps.
- **Mission**: stable ID, unique code, bilingual names, two-letter country code, city, owning organization unit, active/archived status, and UTC timestamps.
- Organization hierarchy is represented by a self-referencing parent relation.
- Mission ownership is a required foreign key to an active organization unit.
- Deletion is soft archival. Active children or missions prevent archival of their parent unit.

## API

All endpoints are versioned under `/api/v1`.

| Method | Route | Purpose |
|---|---|---|
| GET | `/organization-units?page=1&pageSize=20&search=` | Search and paginate active units |
| GET | `/organization-units/{id}` | Read one active unit |
| POST | `/organization-units` | Create a unit |
| PUT | `/organization-units/{id}` | Update a unit |
| DELETE | `/organization-units/{id}` | Archive a unit |
| GET | `/missions?page=1&pageSize=20&countryCode=&search=` | Search and paginate active missions |
| GET | `/missions/{id}` | Read one active mission |
| POST | `/missions` | Create a mission |
| PUT | `/missions/{id}` | Update a mission |
| DELETE | `/missions/{id}` | Archive a mission |

### Validation and invariants

- Codes are normalized to uppercase and must be unique within their entity type.
- Arabic and English names are required.
- Organization types: Ministry, Department, Directorate, Embassy, Consulate, PermanentMission, Other.
- Country code must contain exactly two ASCII letters.
- Parent references must point to active units; self-parenting and hierarchy cycles are rejected.
- A unit with active children or active missions cannot be archived.
- Page size is limited to 100.
- Database foreign keys use restrictive delete behavior.

## Persistence

EF Core maps to PostgreSQL tables `organization_units` and `missions`, with unique code indexes and foreign-key constraints. The checked-in SQL migration is the authoritative initial schema for this module. Apply it to the development database before using the module:

```bash
psql "$ConnectionStrings__DefaultConnection" -v ON_ERROR_STOP=1 -f src/backend/MfaDigital.Api/Infrastructure/Persistence/Sql/001_organization_and_missions.sql
```

For later schema evolution, add an EF Core migration and commit both the migration and updated model snapshot.

## Tests

Integration tests use EF Core InMemory to verify create/read, duplicate code rejection, mission validation, and archive protection. PostgreSQL-specific schema and query behavior must additionally be verified against the PostgreSQL service in CI before production use.

## Explicit exclusions

No authentication or mission-scoped authorization is implied by this module. Those controls must be added before exposing write endpoints outside a trusted development environment. No real citizen, staff, or diplomatic-personnel data is permitted.
