# Security and Data Handling Baseline

## Current operating mode

Planning and prototype only. Use synthetic data exclusively. Do not connect to live government, embassy, identity, passport, civil registry, payment, or consular systems.

## Data classification (provisional)

- Public: approved public announcements and general service guidance.
- Internal: non-sensitive operational configuration and staff workflow metadata.
- Confidential: case records, identity attributes, submitted documents, internal notes, and non-public communications.
- Restricted: credentials, cryptographic keys, biometric material, high-risk identity documents, and security-sensitive government information.

No Confidential or Restricted data is permitted in this prototype repository or its demo environments.

## Minimum controls before handling real data

1. Document legal basis, purpose, data controller/processor responsibilities, and approved retention schedule.
2. Complete privacy impact assessment and threat model.
3. Define identity proofing, MFA, account recovery, session management, and privileged access review.
4. Enforce mission-level authorization on every request and test IDOR/cross-tenant access.
5. Use private object storage, malware scanning, short-lived download links, and audited access.
6. Establish encryption and key management, backups, restore tests, disaster recovery, and incident response.
7. Apply secure development lifecycle, dependency scanning, secret scanning, code review, and penetration testing.
8. Define secure logging and redaction; never log passwords, tokens, full identity documents, or sensitive case payloads.

## Repository controls

- No secrets or real personal data in commits, issues, pull requests, screenshots, or CI logs.
- Public issues must not contain vulnerability details or private operational information.
- Report suspected vulnerabilities privately to the repository owner until a coordinated disclosure process exists.

## Release gate

No official branding, public government service launch, production deployment, or live integration until written authorization, ownership, legal review, and security approval are established.


## Operational reporting and exports (prototype)
- Dashboard reads aggregate counts only; MissionOfficer data is constrained by mission claims.
- Consular-case CSV export is limited to Administrator and OrganizationManager roles and capped at 500 rows.
- The current export contains case identifiers, mission IDs, case type, status, and timestamps only; it excludes beneficiary names, contact details, document metadata, and free-text notes.
- Successful CSV exports and SLA policy changes are recorded in an append-only application audit table. The current application exposes no update/delete endpoints for audit rows; this is not tamper-proof storage and does not prevent privileged database operators from changing records.
- Audit access is restricted to Administrator and OrganizationManager. Audit reasons and metadata must not contain credentials, personal data, or confidential case content.
- SLA policy configuration and monitoring are prototype-only. Policies can be global or overridden per mission; due dates are calculated from case creation time using the currently applicable policy, so policy edits can affect existing open cases. Do not use this prototype for real or confidential records.


## Notification outbox (prototype)
- Notification payloads are synthetic template metadata only; do not include names, contact details, identity data, document contents, case notes, credentials, or other personal/confidential data.
- Enqueue validates event type, channel, JSON syntax, payload size, and an idempotency key. The database enforces unique idempotency keys.
- Delivery uses a fake provider that records acceptance without sending email, SMS, push notifications, or network requests.
- Attempts are bounded (five by default), with exponential retry scheduling and a dead-letter state. Dispatch claiming uses an EF concurrency token; production-grade PostgreSQL worker locking and crash recovery still require integration testing.
- Delivery is at-least-once in the face of process failure between provider acceptance and state persistence; do not describe it as exactly-once delivery.
- Management access is role-restricted; mission-scoped readers see only their assigned missions. The API does not expose payload contents in list responses.
