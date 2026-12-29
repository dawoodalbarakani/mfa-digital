# Identity & Access Control

This module provides local prototype identity management. It is not connected to any government identity provider.

## Capabilities
- One-time initial administrator bootstrap protected by `Bootstrap:Key`; closes permanently once the first user exists.
- ASP.NET Core Identity password hashing and account validation.
- Short-lived JWT access tokens (15 minutes).
- Opaque 14-day refresh tokens stored only as SHA-256 hashes and rotated on refresh.
- Logout revokes active refresh tokens for the current account.
- Administrator-managed user provisioning with one of four roles.
- Optional organization-unit and mission assignments included in the user profile and JWT claims.

## Roles
- `Administrator`: full administrative access.
- `OrganizationManager`: organizational administration role.
- `MissionOfficer`: operational role for assigned missions.
- `ReadOnly`: read-only role.

Role assignment is not itself proof of mission-level authorization. Every future domain endpoint must enforce both its permission and the user's mission assignment; do not rely solely on UI visibility.

## Configuration
Set these values using deployment secrets/environment variables; never commit real values:
- `Authentication__SigningKey`: at least 32 random bytes represented as UTF-8.
- `Authentication__Issuer` (optional; default `MfaDigital`).
- `Authentication__Audience` (optional; default `MfaDigital.Client`).
- `Bootstrap__Key`: one-time high-entropy secret; remove it after bootstrap.

## Endpoints
- `POST /api/v1/identity/bootstrap`
- `POST /api/v1/identity/login`
- `POST /api/v1/identity/refresh`
- `POST /api/v1/identity/logout` (authenticated)
- `POST /api/v1/identity/users` (Administrator)
- `GET /api/v1/identity/me` (authenticated)

Never enable bootstrap in an internet-facing environment. Rate limiting, MFA, email verification, password recovery, audit events, and mission-level resource authorization remain required before any production deployment.
