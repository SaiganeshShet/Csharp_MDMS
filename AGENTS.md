# AGENTS.md — Permanent Repository Rules for MDMS

All tasks in this repository must strictly follow these rules.

## Project Overview & Stack

- **Project:** MDMS (Meter Data Management System)
- **Target Framework:** `net10.0` for all projects
- **Frontend:** `Frontend/MDMS.Web` — ASP.NET Core MVC + Razor + Bootstrap + Chart.js
- **Backend Projects:**
  - `Backend/MDMS.API` — ASP.NET Core Web API
  - `Backend/MDMS.Domain` — Domain entities, enums, and core domain abstractions
  - `Backend/MDMS.Application` — Application services, business logic, and DTOs
  - `Backend/MDMS.Infrastructure` — Persistence, EF Core `DbContext`, migrations, and Identity/data implementations
- Database runs in Docker container mdms-postgres on localhost port 5433, database cs_mdms_db. Connection string comes from user-secrets, never committed. dotnet ef must work without a --connection flag.
- **Auth:** ASP.NET Core Identity + JWT Bearer authentication
- **Core Packages (latest stable `10.x`):**
  - `Microsoft.EntityFrameworkCore`
  - `Npgsql.EntityFrameworkCore.PostgreSQL`
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore`
  - `Microsoft.AspNetCore.Authentication.JwtBearer`

## Architecture & Layering

- **Strict Frontend Isolation:** `Frontend/MDMS.Web` must never reference `Backend/MDMS.Infrastructure` or access the database directly. It only communicates with `Backend/MDMS.API` via typed `HttpClient` services. Never perform raw HTTP calls in Razor views.
- **Thin API Controllers:** API controllers must be thin and contain no EF Core queries. Business logic lives in `Backend/MDMS.Application` services, and persistence lives in `Backend/MDMS.Infrastructure`.
- **Contracts & Models:** Use DTOs for API contracts and ViewModels for the Frontend. Never expose EF entities across API or UI boundaries.
- **UI Layout:** Use one shared layout for all roles, driven by role-specific menu configuration.

## Coding, Data & Database Standards

- **Async Everywhere:** Use `async`/`await` across all I/O, controller actions, services, and data access.
- **Migrations Only:** Use EF Core migrations for all database schema changes.
- **No SQL Concatenation:** Never concatenate strings into SQL queries.
- **UTC Timestamps:** Store, process, and return all timestamps in UTC.
- **Error Handling:** Return RFC 7807 `ProblemDetails` for API errors (`400`, `401`, `403`, `404`, `500`).

## Security, Auth & Domain Constraints

- **Secrets Management:** Never log or persist passwords, JWTs, reset tokens, or secrets. Supply secrets via `dotnet user-secrets` or environment variables. Commit only `appsettings.Example.json` (never real credentials or secrets).
- **Server-Derived Scope:** Always derive role and zone/customer scope from validated JWT claims combined with database records — never trust client-supplied IDs for authorization or scoping.
- **Roles:** `EnterpriseAdmin`, `ZoneAdmin`, `EndUser`.
- **Registration:** No public registration.
- **Meter Ownership & Zone:** A meter has exactly one owner and one zone; a customer can own many meters.

## Out of Scope

Do **not** implement or introduce:
- Payments
- Tariff-based billing
- Automatic alerts
- Live meter ingestion
- RabbitMQ
- SignalR
- Docker

## Post-Task Verification

After every task:
1. Run `dotnet build`.
2. Fix any build errors or warnings that block compilation.
3. Summarise what changed.
