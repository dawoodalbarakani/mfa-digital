# Product Scope — Planning Baseline

## 1. Product intent

Explore a modular digital platform that can support public information, diplomatic-mission discovery, citizen service journeys, consular case handling, and internal administration. This is a planning prototype only. Institutional ownership, legal authority, service eligibility, official processes, and production data sources remain unverified and require formal stakeholder validation.

## 2. User groups (provisional)

- Public visitor: reads public information and service guidance.
- Citizen / applicant: requests an appointment, submits a prototype service request, and tracks its status.
- Consular officer: reviews and processes assigned cases.
- Mission administrator: manages local users, queues, and mission-level configuration.
- Ministry operator: coordinates cross-mission workflows and reporting.
- Content editor: prepares public content for review and publication.
- Auditor / security reviewer: inspects access and immutable audit events.
- Platform administrator: manages technical configuration without automatically receiving access to case contents.

These are conceptual roles, not representations of legally approved government job functions.

## 3. Functional domains

### Public portal
- Bilingual public pages, announcements, service catalogue, FAQs, and accessible contact information.
- Editorial workflow: draft, review, approve, publish, archive.

### Missions directory
- Structured directory of missions and consular coverage information.
- Versioned contact details and opening-hour metadata.
- No real contact details are to be invented or published as official facts.

### Citizen services
- Service discovery, eligibility guidance, appointment requests, case submission, status tracking, and secure messaging as future capabilities.
- Clear distinction between informational guidance and an actual government decision.

### Consular case management
- Configurable case types, checklists, document requirements, assignment, review, decision, and hand-off.
- Workflow configuration must not encode legal requirements until validated by authorized stakeholders.

### Ministry and mission operations
- Organization and mission hierarchy, staff accounts, scoped roles, work queues, service-level metrics, and operational reporting.

### Shared platform capabilities
- Identity and access management, notifications, private document storage, audit trail, localization, reference data, and integration adapters.

## 4. Non-functional requirements

- Security and privacy by design; data minimization and purpose limitation.
- Arabic RTL and English LTR across public and internal experiences.
- Responsive layouts for desktop, tablet, and mobile.
- Accessible interaction patterns targeting WCAG 2.2 AA.
- Auditable administrative and case actions.
- Tenant/mission isolation enforced server-side and verified by tests.
- Resilience, backups, restore drills, observability, and documented incident response before production.

## 5. Explicit exclusions for this phase

- No live government identity verification, passport issuance, visa issuance, civil registry integration, or legal adjudication.
- No collection of real personal, biometric, passport, or consular data.
- No payment collection or real appointment booking.
- No official branding, government domain, production deployment, or claims of government endorsement.

## 6. Open questions for future authorized discovery

- Which authority owns each service and its legally valid workflow?
- Which laws, regulations, retention schedules, and records policies apply?
- What are the approved identity proofing and authentication methods?
- Which missions and organizational units are in scope, and who may access cross-mission cases?
- What are the official languages, accessibility, hosting, residency, and disaster-recovery requirements?
- Which existing systems are authoritative for civil status, passports, payments, and citizen identity?
