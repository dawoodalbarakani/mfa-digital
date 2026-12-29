# Engineering Foundation

## Backend

The initial API lives at `src/backend/MfaDigital.Api` and targets .NET 10. It uses ASP.NET Core minimal APIs, EF Core, Npgsql, OpenAPI, and tagged liveness/readiness health checks.

- `GET /api/v1`: prototype identity and non-official status notice.
- `GET /health/live`: process liveness; does not require PostgreSQL.
- `GET /health/ready`: dependency readiness; checks PostgreSQL connectivity.
- `/openapi/v1.json`: OpenAPI document in Development only.

## Local PostgreSQL

1. Copy `.env.example` to `.env` and change the local-only password if needed.
2. Start PostgreSQL: `docker compose up -d postgres`.
3. Run the API with `ConnectionStrings__DefaultConnection` set to the local connection string.
4. Open `/health/live` and `/health/ready` to verify service and database status.

The sample credentials are strictly for isolated local development. Do not reuse them in shared or deployed environments.

## Build and test

```bash
dotnet restore tests/backend/MfaDigital.Api.Tests/MfaDigital.Api.Tests.csproj
dotnet build tests/backend/MfaDigital.Api.Tests/MfaDigital.Api.Tests.csproj
dotnet test tests/backend/MfaDigital.Api.Tests/MfaDigital.Api.Tests.csproj
```

GitHub Actions runs restore, build, and tests for backend changes. A green workflow must be observed before claiming CI success.

## Current limitations

- No domain modules or real business workflows are implemented yet.
- No database migrations are needed until the first persisted domain entity is introduced.
- No authentication, mission isolation, or document workflows are enabled yet; these are planned next slices and must be implemented before exposing protected operations.
- The API is a planning prototype and must only use synthetic data.
