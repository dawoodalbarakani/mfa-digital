# Identity & Access Control Module

## Purpose
Provides local prototype authentication and authorization for the planning platform. It is not integrated with any official government identity provider.

## Capabilities
- One-time initial administrator bootstrap, protected by a high-entropy secret and closed after the first account exists.
- ASP.NET Core Identity password hashing, unique email, 12-character password policy, and failed-login lockout.
- 15-minute signed JWT access tokens.
- 14-day opaque refresh tokens, stored only as SHA-256 hashes and rotated on refresh.
- Logout revokes active refresh tokens for the account.
- Administrator-only user provisioning, paginated user listing, role/access updates, account disablement, and organization-unit/mission assignment management.
- JWT claims include the user's roles, organization-unit ID and assigned mission IDs.
- Organization endpoints require Administrator or OrganizationManager.
- Mission endpoints require authentication. Mission list and detail reads are filtered by mission assignments unless the caller is Administrator or OrganizationManager. Mission writes require Administrator or OrganizationManager.

## Roles
- `Administrator`: full administration.
- `OrganizationManager`: organization and mission administration.
- `MissionOfficer`: read access limited to assigned missions.
- `ReadOnly`: read access limited to assigned missions.

## Configuration
Configure these as deployment secrets or environment variables:
- `Authentication__SigningKey`: at least 32 cryptographically random bytes.
- `Authentication__Issuer` and `Authentication__Audience` (optional).
- `Bootstrap__Key`: one-time high-entropy bootstrap secret; remove it after bootstrap.

The value in appsettings.json is for local development only and must be overridden in every shared environment. Never expose the bootstrap endpoint to the public internet.

## API
- `POST /api/v1/identity/bootstrap`
- `POST /api/v1/identity/login`
- `POST /api/v1/identity/refresh`
- `POST /api/v1/identity/logout` (authenticated)
- `POST /api/v1/identity/users` (Administrator)
- `GET /api/v1/identity/users?page=1&pageSize=20` (Administrator)
- `PUT /api/v1/identity/users/{id}/access` (Administrator)
- `GET /api/v1/identity/me` (authenticated)

## PostgreSQL
Apply `Infrastructure/Persistence/Sql/002_identity_access.sql` after `001_organization_and_missions.sql`:

```bash
psql "$ConnectionStrings__DefaultConnection" -v ON_ERROR_STOP=1 -f src/backend/MfaDigital.Api/Infrastructure/Persistence/Sql/002_identity_access.sql
```

## Security limitations before production
MFA, email verification, password recovery, comprehensive audit logging, API rate limiting, refresh-token reuse detection and a formal security review remain required. No production deployment is authorized by this prototype.
