# ReserveFlow

ReserveFlow is a .NET platform for event ticketing and appointment booking. It is developed with three complementary objectives:

1. To provide a controlled architecture laboratory for applying Domain-Driven Design, Clean Architecture, and measurable non-functional requirements.
2. To serve as a practical reference implementation for teams and developers building maintainable .NET applications with Clean Architecture.
3. To provide a realistic environment for designing, implementing, and validating CI/CD practices across the software delivery lifecycle.

The project prioritizes architectural clarity, explicit boundaries, repeatable delivery processes, and verifiable engineering outcomes over feature volume. Each capability is expected to exercise a domain boundary, provide measurable evidence for an NFR, or strengthen the automated delivery pipeline.

## Current status

Implemented:

- User registration with validation and password hashing
- Login with JWT issuance
- Organizer, venue, and event creation, publishing/cancellation, and paginated event listing
- Provider profile creation and weekly availability replacement (UC-SCH-01)
- PostgreSQL persistence through EF Core
- Versioned API routes under `/api/v1`
- OpenAPI and Swagger UI in Development
- OpenTelemetry tracing and metrics
- Jaeger, Prometheus, and Grafana development stack
- Custom registration span and metric
- Architecture and booking tests
- GitHub Actions CI (build + test on `main` and pull requests)

The remaining ticket purchasing, appointment booking, payment, outbox, and authorization flows are planned incrementally. CI currently runs build and test on GitHub Actions; containerization, security scanning, deployment, and rollback will be added progressively. See [the project plan](docs/PROJECT.md) and [use-case catalog](docs/USE_CASES.md).

## Architecture

ReserveFlow follows Clean Architecture with feature-first organization:

```text
Api  →  Infrastructure  →  Application  →  Domain
```

```text
src/
├── ReserveFlow.Api
├── ReserveFlow.Application
├── ReserveFlow.Domain
└── ReserveFlow.Infrastructure
tests/
├── ReserveFlow.Booking.Tests
└── ReserveFlow.Architecture.Tests
```

Key rules:

- Domain has no dependency on other project layers.
- Application depends only on Domain.
- Infrastructure implements Application and Domain ports.
- API is the composition root.
- Bounded contexts communicate through IDs, DTOs, and domain events instead of sharing entities.

## Technology

- .NET 10 and ASP.NET Core
- Entity Framework Core 10
- PostgreSQL 16
- FluentValidation
- OpenTelemetry
- Jaeger for distributed traces
- Prometheus for metrics
- Grafana for dashboards
- xUnit and NetArchTest
- Docker Compose
- CI/CD automation (GitHub Actions CI: build + test)

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/get-docker/)
- EF Core CLI tools:

```bash
dotnet tool restore
```

### Run the infrastructure

```bash
docker compose up -d
```

This starts PostgreSQL and the local observability stack.

### Apply database migrations

```bash
dotnet ef database update \
  --project src/ReserveFlow.Infrastructure \
  --startup-project src/ReserveFlow.Api
```

### Run the API

```bash
dotnet run --project src/ReserveFlow.Api --launch-profile http
```

The API is available at `http://localhost:5189`.

Useful endpoints:

- Health: `http://localhost:5189/api/v1/health`
- Swagger UI: `http://localhost:5189/swagger`
- OpenAPI document: `http://localhost:5189/openapi/v1.json`
- User registration: `POST http://localhost:5189/api/v1/users/register`

Example registration request:

```bash
curl -X POST http://localhost:5189/api/v1/users/register \
  -H "Content-Type: application/json" \
  -d '{"email":"customer@example.com","password":"SecurePass123!"}'
```

## Event listing

`GET /api/v1/events?page=1&pageSize=20` lists published events anonymously,
ordered by `startAtUtc`, then `id`. Draft and cancelled events are excluded.
The response contains `items`, `page`, `pageSize`, `totalCount`, and `totalPages`.
Each item includes event, organizer and venue IDs, title, description, and start/end times.

Defaults are page 1 and 20 items; page must be positive and pageSize must be
between 1 and 100. Offsets exceeding the supported integer range return 400,
as do invalid pagination parameters. Empty or out-of-range pages return 200
with an empty `items` array. Counts and items are separate database reads and
may differ during concurrent updates. Redis caching and latency measurements
remain F3 work.

## Creation timestamps

Creation timestamps are managed centrally by `ApplicationDbContext`. Every mapped
`Entity`, including owned `TicketType` and `WeeklyAvailability` rows, receives an
EF Core shadow property named `CreatedAtUtc`, mapped to `created_at_utc`.
There is no corresponding property or audit timestamp argument in domain constructors.

Both synchronous and asynchronous `SaveChanges` paths assign one UTC timestamp
to all new entities in the save, using the injected `TimeProvider`. Updates ignore
changes to this property, preserving the stored creation time. The existing
database columns remain unchanged; this refactoring needs no schema migration.
Domain events retain their explicit `OccurredOnUtc` times, which describe when
the business event occurred rather than when the row was inserted.

Read the timestamp in an EF query with `EF.Property<DateTime>(entity, "CreatedAtUtc")`,
or on a tracked entity with `context.Entry(entity).Property<DateTime>("CreatedAtUtc").CurrentValue`.
Raw SQL and bulk operations that bypass `SaveChanges` must supply creation times themselves.

## Provider profiles and weekly availability

`POST /api/v1/providers` accepts `userId`, `displayName`, `specialty`, and
`defaultDurationMinutes` (1–1440). The user must exist, and each user can have
one provider profile. A successful request returns 201 with `providerId`;
a duplicate profile returns 409. New profiles are Active with an empty schedule.

`PUT /api/v1/providers/{providerId}/weekly-availability` replaces the entire
weekly schedule and returns 204. Example body:

```json
{
  "availability": [
    { "dayOfWeek": 1, "startTime": "09:00:00", "endTime": "12:00:00", "isActive": true },
    { "dayOfWeek": 1, "startTime": "13:00:00", "endTime": "17:00:00", "isActive": true },
    { "dayOfWeek": 2, "startTime": "14:00:00", "endTime": "17:00:00", "isActive": true }
  ]
}
```

Days use .NET DayOfWeek numbers: Sunday=0 through Saturday=6. Times are recurring
local wall-clock times; this use case does not convert them to UTC or generate
dated slots. Time-zone interpretation and date exceptions remain future work.
Ranges must start before they end on the same day. Multiple ranges per day and
adjacent ranges are allowed; overlapping active ranges are rejected. `isActive`
defaults to true. Inactive ranges are stored but do not block active ranges.

An empty `availability` list clears all days. A missing/null list, null entry,
invalid day/time range, overlap, or unknown provider returns 400. Invalid requests
leave the previous schedule intact. These endpoints follow the existing F1 write
API pattern; ownership/RBAC protection remains F2 work, and concurrent update
hardening remains F4 work. Slot listing and appointment booking are separate
use cases (UC-SCH-02/03). Runnable examples are in `http/ReserveFlow.http`.

## Observability

The API emits OpenTelemetry signals through OTLP to the host Alloy collector (LGTM stack):

```text
ReserveFlow.Api
├── traces  (OTLP/gRPC) → localhost:4317 → Alloy → Tempo
├── metrics (OTLP/HTTP) → localhost:4318 → Alloy → Mimir/Prometheus
└── logs    (OTLP/HTTP) → localhost:4318 → Alloy → Loki
```

Docker Compose still runs Jaeger UI, Prometheus, and Grafana for convenience, but **does not** bind host ports 4317/4318 (those belong to Alloy).

Local interfaces:

- Alloy OTLP: `localhost:4317` (gRPC), `localhost:4318` (HTTP)
- Jaeger UI: [http://localhost:16686](http://localhost:16686)
- Prometheus: [http://localhost:9090](http://localhost:9090)
- Grafana (compose): [http://localhost:3000](http://localhost:3000)

Compose Grafana still provisions Prometheus/Jaeger data sources; primary signal path for the running API is Alloy/LGTM.

Configuration is under the `Observability` section. Override with env vars if needed:

```bash
Observability__TracesEndpoint=http://localhost:4317
Observability__MetricsEndpoint=http://localhost:4318/v1/metrics
Observability__LogsEndpoint=http://localhost:4318/v1/logs
```

## Testing

Run the complete test suite:

```bash
dotnet test ReserveFlow.sln
```

Run only architecture rules:

```bash
dotnet test tests/ReserveFlow.Architecture.Tests
```

Build the solution:

```bash
dotnet build ReserveFlow.sln
```

These commands are intended to become mandatory quality gates in the CI pipeline.

## CI/CD roadmap

ReserveFlow also serves as a practical environment for exercising modern software delivery processes. Planned pipeline stages include:

- Restore, build, and automated test execution
- Architecture-rule enforcement
- Code quality, dependency, and security checks
- Reproducible container image builds
- Database migration validation
- Environment-based deployment workflows
- Health verification, rollback, and delivery evidence

CI/CD capabilities will be added incrementally and documented with the same measurable-evidence approach used for other non-functional requirements.

## Documentation

- [Güncel mimari (Türkçe)](docs/ARCHITECTURE.md)

- [Project scope and phase plan](docs/PROJECT.md)
- [Domain model and bounded contexts](docs/DOMAIN.md)
- [Non-functional requirements](docs/NFR.md)
- [Solution structure](docs/STRUCTURE.md)
- [Use-case catalog](docs/USE_CASES.md)

## Development services

Stop the containers:

```bash
docker compose down
```

Stop the containers and remove local data:

```bash
docker compose down -v
```

The second command permanently deletes the local PostgreSQL, Prometheus, and Grafana volumes.

## License

No license has been added yet.
