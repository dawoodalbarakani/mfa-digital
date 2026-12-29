# Domain Glossary (Provisional)

Terms are working labels for the prototype, not official legal definitions. Authorized stakeholders must validate terminology before any institutional use.

| Term | Working meaning |
|---|---|
| Organization | The top-level institutional boundary represented in the prototype. |
| Organization Unit | A ministry, department, directorate, or other organizational node. |
| Mission | An embassy, consulate, or diplomatic representation node. |
| Applicant | A person using a service journey in the prototype. |
| Service Definition | Public-facing information about a service, its steps, and guidance. |
| Appointment Request | A request for a time slot; not a confirmed appointment until accepted by the workflow. |
| Case | A tracked work item associated with a service request. |
| Case Assignment | The allocation of a case to an authorized staff member or queue. |
| Case Decision | A recorded workflow outcome; not a legal determination unless separately authorized. |
| Document Metadata | Descriptive and security metadata for a file stored outside the relational database. |
| Audit Event | A tamper-evident record of a security-relevant or business-significant action. |
| Tenant Scope | The organizational boundary within which a record may be accessed. |

## Modeling rules

- Do not equate a mission with a tenant automatically; model organization hierarchy and access scope explicitly.
- A user's access scope may include one or more organization units, subject to explicit grants.
- Case ownership, current assignment, and applicant identity are separate concepts.
- Public content and confidential case data have different publication and authorization lifecycles.
- Every status transition must have an authorized actor, timestamp, and audit record.
