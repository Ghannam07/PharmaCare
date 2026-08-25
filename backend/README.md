# PharmaCare API

ASP.NET Core 8 Web API backing the PharmaCare storefront (catalog, cart, checkout, orders,
coupons, contact inbox, admin dashboard, health tools).

## Layout

| Project | Responsibility |
| --- | --- |
| `src/PharmaCare.Domain` | Entities, enums, invariants, health-metric calculations |
| `src/PharmaCare.Application` | Feature services, DTOs, FluentValidation validators |
| `src/PharmaCare.Infrastructure` | EF Core persistence, Identity, JWT, seeding, migrations |
| `src/PharmaCare.Api` | Controllers, middleware, Swagger, CORS, rate limiting |
| `tests/PharmaCare.Tests` | xUnit unit tests and `WebApplicationFactory` integration tests |

## Running locally

```bash
cd backend
dotnet restore
dotnet run --project src/PharmaCare.Api
```

Swagger UI is served at `/swagger`, health checks at `/health`.

Development settings use SQL Server at `localhost,1433` and apply migrations plus seed data on
startup. Override the connection string, the JWT signing key and the seeded administrator
credentials before deploying:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "<connection string>" --project src/PharmaCare.Api
dotnet user-secrets set "Jwt:Key" "<32+ character signing key>" --project src/PharmaCare.Api
```

`appsettings.json` ships without a signing key and with `Database:MigrateOnStartup` disabled so
production deployments apply migrations explicitly:

```bash
dotnet ef database update --project src/PharmaCare.Infrastructure --startup-project src/PharmaCare.Api
```

## Tests

```bash
cd backend
dotnet test
```

Integration tests boot the real pipeline against in-memory SQLite, so no database is required.
