# MDMS - Meter Data Management System

Meter Data Management System built on **.NET 10 (`net10.0`)** with PostgreSQL (`cs_mdms_db`).

## Solution Structure

- `Frontend/MDMS.Web` — ASP.NET Core MVC + Razor + Bootstrap + Chart.js (communicates with `MDMS.API` via typed `HttpClient` services; no references to Backend projects)
- `Backend/MDMS.API` — ASP.NET Core Web API (thin controllers, JWT Bearer auth, ProblemDetails, Swagger UI in Development)
- `Backend/MDMS.Application` — Application services, business logic, and DTOs (references `MDMS.Domain`)
- `Backend/MDMS.Domain` — Domain entities, enums, and core abstractions (no project dependencies)
- `Backend/MDMS.Infrastructure` — EF Core `DbContext` (Npgsql), ASP.NET Core Identity, migrations, persistence (references `MDMS.Application`, `MDMS.Domain`)
- `Tests/MDMS.Tests` — xUnit test project (references `MDMS.Domain`, `MDMS.Application`)

## Local Ports

Both apps run independently on fixed ports defined in each project's `Properties/launchSettings.json`:

| App | HTTPS | HTTP | Notes |
| --- | --- | --- | --- |
| `Backend/MDMS.API` | `https://localhost:7001` | `http://localhost:5001` | Swagger UI (Development only): `https://localhost:7001/swagger` |
| `Frontend/MDMS.Web` | `https://localhost:7002` | `http://localhost:5002` | MVC Web UI |

## Configuration & Secrets

Only `appsettings.Example.json` files are committed. Supply secrets and environment-specific settings via `dotnet user-secrets` or environment variables (or a local gitignored `appsettings.Development.json`).

### Backend (`Backend/MDMS.API`)

Configure via `dotnet user-secrets --project Backend/MDMS.API`:

- `ConnectionStrings:DefaultConnection` (see Database setup below; keep the real password in user-secrets)
- `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key`, `Jwt:ExpiryMinutes`
- `Smtp:Host`, `Smtp:Port`, `Smtp:Username`, `Smtp:Password`, `Smtp:FromEmail`, `Smtp:FromName`, `Smtp:EnableSsl`
- `Cors:AllowedOrigins:0`, `Cors:AllowedOrigins:1`, ... (e.g. `https://localhost:7002`, `http://localhost:5002`)

### Frontend (`Frontend/MDMS.Web`)

Configure via `dotnet user-secrets --project Frontend/MDMS.Web` or environment variables:

- `Api:BaseUrl` (default API URL: `https://localhost:7001`)

## Build & Run

```powershell
dotnet build
dotnet test

# Run API and Web independently (in separate terminals)
dotnet run --project Backend/MDMS.API
dotnet run --project Frontend/MDMS.Web
```

## Database setup

Stop running apps before `dotnet build` or `dotnet ef` commands; Windows can lock the project DLLs while an app is running.

Start PostgreSQL in its own Docker container:

```powershell
docker run -d --name mdms-postgres -e POSTGRES_PASSWORD=<your-password> -e POSTGRES_DB=cs_mdms_db -p 5433:5432 postgres:17
```

Store the connection string in API user-secrets (never commit a real password):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=127.0.0.1;Port=5433;Database=cs_mdms_db;Username=postgres;Password=<your-password>" --project Backend/MDMS.API
```

Apply database migrations:

```powershell
dotnet ef database update --project Backend/MDMS.Infrastructure --startup-project Backend/MDMS.API
```

To add a new migration in future tasks:

```powershell
dotnet ef migrations add <MigrationName> --project Backend/MDMS.Infrastructure --startup-project Backend/MDMS.API --output-dir Persistence/Migrations
```

## Development Seed Data & Accounts

In `Development` mode, `Backend/MDMS.API` automatically runs an idempotent, deterministic `Bogus` seed (`MdmsDbSeeder`) on startup once `ConnectionStrings:DefaultConnection` is configured and migrations are applied (re-running skips if data already exists).

- **Default Development Password:** `MdmsDev@2026!` (stored as Identity password hashes via `UserManager`; optionally overridable via `Seed:DevPassword` in `user-secrets` or environment variables)
- **Enterprise Admin:** `enterprise@mdms.test`
- **Zone Admins:**
  - `zone1@mdms.test` — Bengaluru Central (`560001`)
  - `zone2@mdms.test` — Mumbai West (`400050`)
  - `zone3@mdms.test` — Pune East (`411014`)
  - `zone4@mdms.test` — Hyderabad South (`500001`)
- **Customers (`EndUser`):** `customer1@mdms.test` through `customer48@mdms.test` (12 per zone; `customer1@mdms.test` owns 3 meters with full daily readings across all 12 months plus 24-hour interval readings)



## CSV imports and exports

Meter and customer exports are available at `GET /api/exports/meters` and `GET /api/exports/customers`; they accept the same list filters and enforce the caller's data scope. Text cells beginning with `=`, `+`, `-`, or `@` are prefixed with an apostrophe in exported CSV files to prevent spreadsheet formula execution.

Upload customer CSV files to `POST /api/imports/customers` with `FullName,Email` and optional `Phone,ZoneId` columns. EnterpriseAdmin imports must provide `ZoneId`; ZoneAdmin imports are assigned to the administrator's own zone. Meter CSV files use `MeterNumber,OwnerEmail,ZoneId,InstalledDate,TariffCategory,Address`; ZoneAdmin imports may omit `ZoneId`, but any supplied zone must be their own.

Upload requests create a preview job with row-level validation results. Confirm it with `POST /api/imports/{jobId}/confirm`. Confirmation is all-or-nothing: if any row is invalid, or a referenced record changes after preview, no rows are committed. Download row errors from `GET /api/imports/{jobId}/errors.csv`. Bulk deactivation endpoints return an outcome for each submitted record.
