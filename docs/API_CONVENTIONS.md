# API Conventions (Provisional)

## Routing and contracts

- Prefix application routes with `/api/v1`.
- Use resource-oriented nouns and HTTP semantics.
- Keep public portal read endpoints separate from authenticated applicant and staff endpoints.
- Return DTOs; never serialize EF Core entities directly.
- Publish and validate the OpenAPI document in CI.

## Responses and errors

- Use `application/problem+json` (Problem Details) for errors.
- Include stable machine-readable error codes where clients need to branch.
- Do not expose stack traces, SQL, internal hostnames, or sensitive authorization details.
- Use consistent validation responses and correlation identifiers.

## Pagination and filtering

- Require bounded pagination for collection endpoints.
- Allowlist sortable and filterable fields; do not translate arbitrary client expressions into database queries.
- Set conservative maximum page sizes and request body limits.

## Authentication and authorization

- Browser-facing endpoints must use the selected secure session strategy and CSRF protections where applicable.
- Authorization is enforced server-side for every object and action.
- Resolve mission/organization scope from authenticated permissions and trusted server-side data, never from an untrusted client-supplied tenant identifier.
- Deny by default. Hiding a UI control is not authorization.

## Reliability

- Use idempotency keys for operations where retries could create duplicate appointments, cases, payments, or other consequential records.
- Define concurrency behavior for case transitions and appointment allocation.
- Use explicit time-zone identifiers for local schedules; persist timestamps as instants.

## Observability and privacy

- Propagate correlation IDs across API and background processing.
- Log security and workflow metadata, not document contents, credentials, tokens, or full identity attributes.
- Redact personal data from traces and error reports.
