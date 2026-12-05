# Kcetas — Subscriber Management System

Subscriber management for electricity distribution / retail sales processes (internship project, for training).
Tariffs and tax rates are **simulation** values; the GİB / ERP / SMS integrations are **mocks**.

## Structure

```
apps/backend/          .NET 10 modular monolith
  src/Api/             application entry point: wires the modules together
  src/Modules/         Auth, Locations, Subscriptions, Meters, WorkOrders, Billing, Notifications,
                       Settings (parameters), Documents, Complaints (objections/complaints), Audit
                       (each module: Domain / Features / Infrastructure / Contracts / Test)
  src/Testing/         integration tests
  src/Tools/DevSeed/   large-volume synthetic demo data
docker-compose.yml     PostgreSQL 18 + pgAdmin + migration + API (localhost only)
```

Modules depend on each other **only through their `Contracts` projects**; no module queries another module's schema.

## Running

```bash
cp .env.example .env            # fill in the values (Postgres, JWT_SECRET, ADMIN_EMAIL/PASSWORD)
docker compose up -d db pgadmin # db: 127.0.0.1:5432, pgAdmin: http://localhost:5050

cd apps/backend
dotnet tool restore
dotnet run --project src/Api -- --migrate   # apply the migrations of every module
dotnet run --project src/Api                # http://localhost:5224/scalar
```

On first start, if the database has no Admin, one is created from `ADMIN_EMAIL` / `ADMIN_PASSWORD` in `.env`.

### Migrations

Every module has its own DbContext and schema. To add a migration to one module (from `src/Api`):

```bash
dotnet ef migrations add <Name> --project ../Modules/<Module> --context <Module>DbContext --output-dir Infrastructure/Persistence/Migrations
dotnet ef database update --project ../Modules/<Module> --context <Module>DbContext
```

### Docker

```bash
docker compose up -d        # db + pgAdmin + migration + API (http://localhost:8080/scalar)
docker compose up -d db     # database only (when running the API with dotnet run)
```

### Tests

```bash
cd apps/backend && dotnet test   # unit tests + integration tests on a throwaway database (Postgres must be running)
```

### Demo data (requirement: at least 500,000 rows of readings + invoices)

```bash
dotnet run --project src/Tools/DevSeed                # 25,000 subscribers -> 300,000 readings + 275,000 invoices (~2 million rows, ~20 s)
dotnet run --project src/Tools/DevSeed -- --count 5000
dotnet run --project src/Tools/DevSeed -- --clean     # delete the demo data
```

Demo records are clearly marked: `[DEMO]` in the last name and address, `DEMO-` in the meter serial number.
