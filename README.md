# Kcetas — Subscriber Management System

A backend for the customer lifecycle of an electricity distribution company: subscribers, consumption points,
contracts, meters, readings, field work orders, invoicing, payments, integrations and auditing.

Built as an internship project to practise a **modular monolith** on **.NET 10** and **PostgreSQL** with
real-world rules: state machines, idempotent cross-module commands, a transactional outbox, personal data
masking, an append-only audit log and millions of rows of synthetic data.

> **Disclaimer.** This is a training project and is not affiliated with, endorsed by, or used by any
> electricity distribution or retail company. Tariffs and tax rates are **simulation values**, external systems
> (GİB e-invoicing, ERP, SMS) are **mocks**, and all bundled data is **synthetic**.

## Highlights

- **11 modules, 81 endpoints**, each module with its own schema, migrations and contracts.
- **Full chain:** subscriber → consumption point → contract → meter installation → readings → invoice →
  approval → e-invoice delivery → payment → disconnection / reconnection → termination with closing invoice.
- **Rules in the domain:** one open contract per point, consumption only within one meter installation,
  anomaly review before billing, debt-based disconnection after a waiting period, protected customers.
- **Reliable integrations:** transactional outbox, idempotency keys, exponential backoff, manual intervention.
- **Security and privacy:** JWT + rotating refresh tokens, lockout without user enumeration, rate limiting,
  role policies, read-only auditor, KVKK-style personal data masking, demo data mode.
- **Audit log** of every insert, update and delete across all modules, without code in the modules.
- **Offline field sync:** queued readings can be sent repeatedly without duplicates.
- **Volume:** a generator loads ~2.2 million rows in ~20 s; endpoints respond in 3–130 ms on that data.
- **Tests:** unit tests per module and integration tests on a throwaway PostgreSQL database.

## Documentation

| Document | Contents |
|---|---|
| [docs/PRD.md](docs/PRD.md) | Product requirements: users, concepts, functional and non-functional requirements, acceptance scenarios |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Modules and dependencies, persistence, security, audit, outbox, key flows, performance, decisions |
| `http://localhost:5224/scalar` | Interactive API reference (development) |

## Tech stack

.NET 10 · ASP.NET Core · EF Core 10 · PostgreSQL 18 · Npgsql · Scalar (OpenAPI) · xUnit · Docker

## Getting started

### Prerequisites

- [Docker](https://www.docker.com/) (for PostgreSQL, or for everything)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (to run the API and the tests locally)

### 1. Configure

```bash
cp .env.example .env
```

Fill in at least the database credentials, `JWT_SECRET` (`openssl rand -base64 48`), and `ADMIN_EMAIL` /
`ADMIN_PASSWORD` for the first administrator.

### 2a. Run everything with Docker

```bash
docker compose up -d
```

| Service | URL |
|---|---|
| API reference (Scalar) | http://localhost:8080/scalar |
| Health | http://localhost:8080/health |
| pgAdmin | http://localhost:5050 (server host: `db`) |

Migrations run automatically in a one-off `migrate` container before the API starts.

### 2b. Run the API locally

```bash
docker compose up -d db pgadmin

cd apps/backend
dotnet tool restore
dotnet run --project src/Api -- --migrate   # apply the migrations of every module, then exit
dotnet run --project src/Api                # http://localhost:5224/scalar
```

### 3. Sign in

```bash
curl -s -X POST http://localhost:5224/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"email":"<ADMIN_EMAIL>","password":"<ADMIN_PASSWORD>"}'
```

Use the returned `accessToken` as `Authorization: Bearer <token>` (in Scalar: the **Authentication** box).
Create other users with `POST /auth/register` and one of the roles listed in the
[PRD](docs/PRD.md#3-users-and-roles).

### 4. Load demo data (optional)

```bash
cd apps/backend
dotnet run --project src/Tools/DevSeed                # 25,000 subscribers → ~2.2 million rows (~20 s)
dotnet run --project src/Tools/DevSeed -- --count 5000
dotnet run --project src/Tools/DevSeed -- --clean     # remove the demo data
```

Demo records are clearly marked: `[DEMO]` in the last name and address, `DEMO-` in meter serial numbers.

## Configuration

All configuration comes from environment variables (`.env` in development).

| Variable | Required | Description |
|---|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | yes | Database name and credentials (shared by compose and the API) |
| `POSTGRES_HOST` | no | Database host; `localhost` by default, `db` inside compose |
| `JWT_SECRET` | yes | Token signing key, at least 32 characters |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | first run | First Admin, created only if no Admin exists |
| `PGADMIN_EMAIL`, `PGADMIN_PASSWORD` | compose | pgAdmin sign-in |
| `KCETAS_DATA_MODE` | no | `Demo` (default): synthetic data confirmation and warning headers; `Production`: off |
| `CORS_ORIGINS` | no | Allowed frontend origins, comma-separated (development default: `localhost:3000`, `localhost:5173`) |
| `AUTH_RATE_LIMIT_PER_MINUTE` | no | Requests per minute per IP on auth endpoints (default 10) |
| `TRUSTED_PROXIES` | no | Proxy IPs whose `X-Forwarded-For` is trusted |

Business values (due days, disconnection waiting period, fees, anomaly factor, retry limit, mandatory field
photos, complaint response days) live in the database and are changed with `PUT /parameters/{key}`.

## Project structure

```
apps/backend/
  src/Api/                    host: module wiring, pipeline, OpenAPI, /health, --migrate
  src/Modules/
    Auth/                     users, roles, tokens, policies
    Locations/                provinces and districts
    Subscriptions/            subscribers, consumption points, contracts
    Meters/                   meters, readings, offline sync
    WorkOrders/               field work orders
    Billing/                  tariffs, invoices, payments, outbox
    Notifications/            mock SMS / email and their log
    Settings/                 operating parameters
    Documents/                photos, reports, identity documents, contract documents
    Complaints/               objections and complaints
    Audit/                    change log of every module
  src/Testing/                integration tests
  src/Tools/DevSeed/          synthetic bulk data
docs/                         PRD and architecture
docker-compose.yml            PostgreSQL, pgAdmin, migrate, API (localhost only)
```

Each module follows the same layout — `Contracts/`, `Domain/`, `Features/`, `Infrastructure/`,
`Integration/`, `Test/` — and depends on other modules only through their `Contracts` projects.
See [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Development

```bash
cd apps/backend
dotnet build
dotnet test     # unit tests + integration tests (needs PostgreSQL running; uses a throwaway database)
```

Add a migration to a module (from `apps/backend/src/Api`):

```bash
dotnet ef migrations add <Name> --project ../Modules/<Module> --context <Module>DbContext \
  --output-dir Infrastructure/Persistence/Migrations
```

## Roadmap

- [ ] Web back-office
- [ ] Mobile field app (the offline sync API is ready)
- [ ] Multi-rate (T1/T2/T3) and pro-rata billing
- [ ] Contract versioning
- [ ] Real PDF output for invoices and contracts
- [ ] Import/export with external systems

## License

Copyright (c) 2026 tunaaocal. **All rights reserved.**

This repository is public for viewing and portfolio purposes only. It is **not open source**: no permission is
granted to use, copy, modify or distribute the code. See [LICENSE](LICENSE).
