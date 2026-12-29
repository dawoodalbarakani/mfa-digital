# ADR-0001: Backend Platform and Persistence

- Status: Accepted for the independent prototype
- Date: 2026-12-30

## Context

The platform needs a maintainable API foundation for bilingual public experiences, mission-scoped workflows, administrative functions, and PostgreSQL persistence. The project is planning-only and must not imply government authorization.

## Decision

- Use ASP.NET Core Web API with C# on the current .NET LTS release at implementation time (target .NET 10 LTS unless compatibility or support checks indicate otherwise).
- Use PostgreSQL as the primary relational database.
- Use Entity Framework Core with the Npgsql provider for persistence and migrations.
- Start as a modular monolith with explicit module ownership and dependency direction.
- Use OpenAPI for the HTTP contract.
- Keep frontend and backend independently deployable, while maintaining a single repository initially.

## Consequences

- The team benefits from a cohesive .NET ecosystem and strongly typed contracts.
- EF Core migrations and PostgreSQL constraints provide a reviewable schema-evolution path.
- Module boundaries must be enforced in project references and tests; folders alone are not sufficient boundaries.
- Avoid premature distributed messaging, service mesh, Kubernetes, and per-module databases.
- Re-evaluate service extraction only when operational evidence supports it.

## Rejected alternatives

- Microservices from day one: rejected due to unnecessary operational and consistency complexity at prototype scale.
- Node/NestJS backend: rejected because ASP.NET Core was explicitly selected.
- Multiple databases per mission: rejected initially; tenant isolation is enforced logically and tested, with database-per-tenant reconsidered only if risk or regulatory requirements demand it.
