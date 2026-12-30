# Identity & Access Control

This module provides local prototype identity management. It is not connected to any government identity provider.

## Capabilities
- One-time initial administrator bootstrap protected by `Bootstrap:Key`; closes permanently once the first user exists.
- ASP.NET Core Identity password hashing and account validation.
- Short-lived JWT access tokens (15 minutes).
- Opaque 14-day refresh tokens stored only as SHA-256 hashes, rotated within a stable session family.
- Refresh-token reuse detection: reuse of a revoked token revokes all refresh tokens in that family.
- Session listing and per-session refresh-token revocation.
- TOTP authenticator MFA enrollment, verification and one-time recovery codes.
- MFA login challenge tokens are opaque, hashed at rest, single-use by application logic, and expire after five minutes.
- Logout revokes the current session family when the JWT contains a session identifier.
- Administrator-managed user provisioning with one of four roles.
- Optional organization-unit and mission assignments included in the user profile and JWT claims.

## Roles
- `Administrator`: full administrative access.
- `OrganizationManager`: organizational administration role.
- `MissionOfficer`: operational role for assigned missions.
- `ReadOnly`: read-only role.

Role assignment is not itself proof of mission-level authorization. Every future domain endpoint must enforce both its permission and the user's mission assignment; do not rely solely on UI visibility.

## MFA flow
1. Authenticated user calls `POST /api/v1/identity/mfa/setup` and configures the returned shared key / otpauth URI in an authenticator app.
2. User confirms with `POST /api/v1/identity/mfa/enable`; recovery codes are returned once and must be stored securely.
3. Subsequent password login returns `twoFactorRequired` and a short-lived challenge token instead of JWTs.
4. Complete login with `POST /api/v1/identity/login/2fa` and an authenticator or recovery code.

No email or SMS delivery is configured. MFA uses TOTP authenticator apps only.

## Session behavior and limitations
- A session is represented by a refresh-token family. Refresh rotation preserves its family identifier.
- Revoking a session prevents further refreshes; already-issued access JWTs remain valid until their 15-minute expiry because request-time JWT session introspection is not enabled yet.
- Reuse detection and challenge single-use checks are application-level checks. Production hardening still needs atomic database-level consumption/serialization and PostgreSQL concurrency tests to close concurrent replay races.
- Session records currently expose timestamps and active/current state only; device fingerprinting and IP collection are intentionally omitted.

## Configuration
Set these values using deployment secrets/environment variables; never commit real values:
- `Authentication__SigningKey`: at least 32 random bytes represented as UTF-8.
- `Authentication__Issuer` (optional; default `MfaDigital`).
- `Authentication__Audience` (optional; default `MfaDigital.Client`).
- `Bootstrap__Key`: one-time high-entropy secret; remove it after bootstrap.

Never enable bootstrap in an internet-facing environment. This remains a planning prototype with synthetic data and no official government integrations.
