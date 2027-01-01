# Development

How to configure, change and test the project. To just run it, see the [README](../README.md#run-it).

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
See [ARCHITECTURE.md](ARCHITECTURE.md).

## Build, test and migrations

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
