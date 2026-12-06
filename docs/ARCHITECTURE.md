# Architecture

Kcetas is a **modular monolith**: one deployable ASP.NET Core application made of independent modules,
each owning its domain, its database schema and its HTTP endpoints. Modules talk to each other only through
small, explicit contracts. This keeps the simplicity of a single process and a single database while
preserving the boundaries that would allow a module to be split out later.

- [Tech stack](#tech-stack)
- [Solution layout](#solution-layout)
- [Modules](#modules)
- [Module anatomy](#module-anatomy)
- [Rules between modules](#rules-between-modules)
- [Persistence](#persistence)
- [Request pipeline](#request-pipeline)
- [Authentication and authorization](#authentication-and-authorization)
- [Personal data](#personal-data)
- [Audit log](#audit-log)
- [Integration outbox](#integration-outbox)
- [Background work](#background-work)
- [Key flows](#key-flows)
- [Performance](#performance)
- [Testing](#testing)
- [Deployment](#deployment)
- [Decisions and trade-offs](#decisions-and-trade-offs)
- [Adding a module](#adding-a-module)

## Tech stack

| Concern | Choice |
|---|---|
| Runtime | .NET 10, ASP.NET Core controllers |
| Database | PostgreSQL 18 |
| ORM | EF Core 10 + Npgsql |
| API docs | Built-in OpenAPI document + Scalar UI |
| Auth | JWT bearer (HS256) + rotating refresh tokens |
| Tests | xUnit, `WebApplicationFactory`, throwaway PostgreSQL database |
| Container | Multi-stage Dockerfile, chiseled runtime image |
| Config | Environment variables (`.env` loaded with DotNetEnv in development) |

## Solution layout

```
apps/backend/
├── Kcetas.slnx
├── Dockerfile
├── src/
│   ├── Api/                      host: wires modules, pipeline, OpenAPI, health, --migrate
│   ├── Modules/
│   │   └── <Module>/
│   │       ├── Contracts/        public interfaces + DTOs (separate project)
│   │       ├── Domain/           entities, state machines, pure rules
│   │       ├── Features/         HTTP endpoints, one folder per use case
│   │       ├── Infrastructure/   DbContext, migrations, workers, adapters
│   │       ├── Integration/      implementations of this module's Contracts
│   │       ├── Test/             unit tests (separate project)
│   │       └── <Module>Module.cs DI registration (AddXxxModule)
│   ├── Testing/Kcetas.IntegrationTests/
│   └── Tools/DevSeed/            synthetic bulk data generator
```

## Modules

| Module | Schema | Owns |
|---|---|---|
| **Auth** | `auth` | Users, roles, sign-in, refresh tokens, authorization policies |
| **Locations** | `locations` | Provinces and districts (seed data) |
| **Subscriptions** | `subscriptions` | Subscribers, consumption points, contracts, contract documents |
| **Meters** | `meters` | Meters, installations, readings, anomaly review, offline sync |
| **WorkOrders** | `work_orders` | Field work orders and their effects |
| **Billing** | `billing` | Tariffs, invoices, payments, service charges, prints, integration outbox |
| **Notifications** | `notifications` | Subscriber notifications (mock SMS/email) and their log |
| **Settings** | `settings` | Operating parameters |
| **Documents** | `documents` | Uploaded and generated documents |
| **Complaints** | `complaints` | Objections and complaints |
| **Audit** | `audit` | Append-only change log of every module |

### Dependencies

Arrows point to the module whose **Contracts** project is referenced. Every module also references
`Auth.Contracts` (current user, roles, policies); those arrows are omitted.

```mermaid
graph LR
    Subscriptions --> Locations
    Subscriptions --> Meters
    Subscriptions --> WorkOrders
    Subscriptions --> Billing
    Subscriptions --> Documents
    WorkOrders --> Meters
    WorkOrders --> Subscriptions
    WorkOrders --> Billing
    WorkOrders --> Documents
    WorkOrders --> Settings
    Billing --> Subscriptions
    Billing --> Meters
    Billing --> Notifications
    Billing --> Settings
    Meters --> Documents
    Meters --> Settings
    Notifications --> Subscriptions
    Complaints --> Subscriptions
    Complaints --> Billing
    Complaints --> Meters
    Complaints --> Notifications
    Complaints --> Settings
```

Cycles such as Subscriptions ⇄ Billing are allowed **only between Contracts projects**, which contain
nothing but interfaces and records, so the build graph stays acyclic: a module project never references
another module project.

**Audit** depends on nobody and nobody depends on it: it plugs into every DbContext as an EF Core interceptor.

## Module anatomy

A feature is a vertical slice: the controller, its request/response records and its query live together
in `Features/<UseCase>/`. There is no generic repository or service layer; controllers use the module's
`DbContext` directly and call domain methods for anything with rules.

**Domain** classes are the only place where state changes:

- Entities are `sealed`, with private setters and a private constructor.
- Creation goes through a static `Create` factory that validates its input.
- State transitions are methods (`Activate`, `Suspend`, `Approve`, `MarkFailed`, …) that throw on an invalid
  transition; controllers translate those exceptions to `400`/`409`.
- Pure calculations (`InvoiceCalculator`, `ReadingRules`, `TurkishIds`, `ContractDocument`) have no I/O and are
  unit tested to the cent.
- Ids are `Guid.CreateVersion7()` (time-ordered, index-friendly); human-facing numbers come from database
  sequences.

## Rules between modules

1. **Only Contracts.** A module may reference another module's `Contracts` project, never its implementation.
2. **No shared tables.** A module never queries another module's schema; it asks through an interface
   (`IConsumptionPoints`, `IMeterReadings`, `IDebts`, …).
3. **Ids, not foreign keys.** Cross-module references are plain ids plus, where useful, a copy of the value at
   that moment (an invoice stores the subscriber name it was issued to). Real foreign keys exist only inside
   a module.
4. **Commands are idempotent.** When one module tells another to do something, the call carries a key
   (work order id, invoice id, client id) so a retry never applies the change twice. Example: completing a
   work order calls `IMeterOperations.Install(workOrderId, …)` first and saves the work order second; if the
   second save fails, retrying the completion returns `AlreadyApplied` from Meters.
5. **Inversion for plug-ins.** When a module must not know its callers, it defines the interface and the
   callers implement it. Documents defines `IDocumentOwner`; Subscriptions, WorkOrders and Meters register
   implementations so Documents can check that an owner exists without referencing them.

## Persistence

- One PostgreSQL database, **one schema per module**, one `DbContext` per module.
- Each module keeps its migrations and its own `__ef_migrations_history` table inside its schema.
- `dotnet Api.dll --migrate` finds every registered `DbContext` and applies its migrations, then exits.
- Column names are `snake_case`; enums are stored **by name** (`"Active"`, not `1`).
- Invariants that must survive concurrency are enforced by the database, typically with **partial unique
  indexes**:

| Rule | Index |
|---|---|
| One open contract per point | `subscriptions(consumption_point_id) WHERE status <> 'Terminated'` |
| One installed meter per point | `meters(consumption_point_id) WHERE consumption_point_id IS NOT NULL` |
| One pending reading per meter | `meter_readings(meter_id) WHERE status = 'PendingReview'` |
| One open work order per point and type | `work_orders(consumption_point_id, type) WHERE status IN (...)` |
| One invoice awaiting approval per contract | `invoices(subscription_id) WHERE status = 'Calculated'` |
| One open objection per invoice / reading | `complaints(invoice_id) WHERE status IN ('Open','InReview')` |
| One message per invoice + target + event | `integration_outbox(idempotency_key)` |

Code checks first for a friendly error; the index catches the race and the controller returns `409`.

## Request pipeline

```
ForwardedHeaders (only with TRUSTED_PROXIES)
→ ExceptionHandler (ProblemDetails)
→ demo-mode warning headers
→ HTTPS redirection
→ CORS
→ rate limiter (auth endpoints)
→ authentication (JWT)
→ authorization (policies, read-only filter for Auditor)
→ controllers / health check
```

`GlobalExceptionHandler` maps uncaught exceptions: `ArgumentException → 400`, `InvalidOperationException → 409`,
unique violations `→ 409`, everything else `→ 500` with only a trace id outside development.

## Authentication and authorization

- `POST /auth/login` returns a 15-minute JWT and a 7-day refresh token. Refresh tokens are random 256-bit values
  stored as SHA-256 hashes and rotated on every use; presenting a revoked token revokes all of the user's sessions.
- Five wrong passwords lock the account for 15 minutes. A locked account, an unknown email and a wrong
  password produce the same response (a dummy hash is computed for unknown users) so emails cannot be enumerated.
- Auth endpoints are rate limited per IP (`AUTH_RATE_LIMIT_PER_MINUTE`).
- The first Admin is created at startup from `ADMIN_EMAIL` / `ADMIN_PASSWORD` only if no Admin exists.
- Authorization uses **named policies** defined once in `AuthModule` (`ManageInvoices`, `ReviewReadings`,
  `ManageComplaints`, …). Modules reference policy names from `Auth.Contracts`, never role names.
- `ReadOnlyRoleFilter` rejects every non-GET request from the Auditor role, so no endpoint can forget it.

## Personal data

- `AuthRoles.CanViewPersonalData` decides who sees personal data unmasked (Admin, CustomerRepresentative,
  ContractOfficer); response mappers apply `PersonalDataMask` for everyone else.
- The audit log masks personal fields and never stores secrets or large content.
- Integration payloads contain only what is printed on the invoice.
- `KCETAS_DATA_MODE=Demo` (default) requires a synthetic data confirmation for new subscribers, marks them
  synthetic and adds `X-Data-Mode` / `X-Data-Warning` headers to every response.

## Audit log

`AuditInterceptor` is a singleton `SaveChangesInterceptor` that every module adds to its `DbContext` by
resolving `IInterceptor` from DI. It works in two steps:

1. **SavingChanges** — capture added/modified/deleted entries and their original values.
2. **SavedChanges** — after a successful save, add database-generated values and write one row per entity to
   `audit.audit_log` (user, IP, trace id, schema, table, entity id, JSON changes) in a separate scope.

Trade-off: the audit row is written after the business transaction commits. If writing the audit fails,
the error is logged but the business change stands. Full atomicity would require an audit table per module.

## Integration outbox

Approving an invoice must eventually send it to GİB and the ERP, exactly once, even if the API crashes or the
receiver times out.

```mermaid
sequenceDiagram
    participant U as Billing specialist
    participant API as InvoicesController
    participant DB as PostgreSQL
    participant W as OutboxWorker
    participant X as GİB / ERP (mock)

    U->>API: POST /invoices/{id}/approve
    API->>DB: one transaction: invoice = Approved,<br/>outbox rows (GİB + ERP, idempotency keys)
    API-->>U: 200
    loop every 5 s
        W->>DB: SELECT ... FOR UPDATE SKIP LOCKED (due, pending)
        W->>X: send(payload, idempotency key)
        alt accepted (or duplicate key)
            X-->>W: reference
            W->>DB: message = Sent, invoice.IntegrationStatus = Sent
        else transient error
            W->>DB: attempt++, next attempt = now + 10 s × 2^n
        else permanent error / attempts exhausted
            W->>DB: ManualIntervention (retry from the API later)
        end
    end
```

- The receiver treats a repeated idempotency key as a duplicate and returns the same reference, so "sent but
  the response was lost" never creates a second document.
- Cancelling a sent invoice enqueues a cancellation notice; messages not yet sent are skipped.
- The retry limit is a parameter. `MockIntegrationClient` scenarios (schema error, unknown recipient,
  timeout, fail-twice-then-succeed) can be switched at runtime in development.

## Background work

| Worker | Interval | Job |
|---|---|---|
| `OutboxWorker` | 5 s | Deliver due integration messages |
| `RefreshTokenCleanup` | 6 h | Delete refresh tokens expired or revoked more than 30 days ago |
| `AdminBootstrapper` | startup | Create the first Admin if none exists |

The overdue check (`POST /collections/overdue-check`) is an endpoint meant to be triggered by a scheduler.

## Key flows

### Termination with closing invoice (ABN-06)

```mermaid
sequenceDiagram
    participant S as Subscriptions
    participant W as WorkOrders
    participant M as Meters
    participant B as Billing

    S->>S: Terminate contract (point becomes Passive)
    S->>W: IWorkOrderRequests.RequestFinalReading
    Note over W: technician completes the work order
    W->>M: IMeterOperations.RecordFinalReading(workOrderId)
    W->>B: IClosingInvoices.Create(subscriptionId, until)
    B->>M: IMeterReadings.ListAtPointAfter(...)
    B->>B: InvoiceFactory → closing invoice (Calculated)
```

### Disconnection for debt (SAH-01, SAH-04, SAH-06, SAH-07)

1. `overdue-check` sends a mandatory SMS for invoices past their due date and stamps the warning time.
2. `POST /work-orders` (Disconnection) asks `IDebts`: overdue debt, warning sent, waiting period (business
   days, parameter) passed. Protected subscribers are blocked or need supervisor approval.
3. Completion records the disconnection index and seal (Meters) and suspends the contract (Subscriptions).
4. Reconnection is refused until the debt is paid; completion reseals the meter, reactivates the contract and
   adds the reconnection fee (Billing) to the next invoice.

## Performance

Measured with the demo generator's 25,000 subscribers (~2.2 million rows): list, search and report endpoints
respond in 3–130 ms.

- Every list filter has an index; reports filter by indexed dates (`issue_date`, `read_at`).
- Unpaid invoices have a small partial index (`status = 'Approved' AND payment_status <> 'Paid'`) that stays
  small as paid invoices accumulate.
- Subscriber name search uses `pg_trgm` GIN indexes on the exact expression EF Core generates.
- The invoice list supports keyset pagination (`?after=<cursor>`).
- Reports aggregate in SQL (`GROUP BY`); rows are never loaded into memory to be counted.
- Known limits at much larger volumes: exact `total` counts on lists, offset pagination outside invoices,
  the audit log growth (needs partitioning and retention), documents stored in the database.

## Testing

- **Unit tests** per module (`src/Modules/<Module>/Test`): domain rules, state machines, calculations.
- **Integration tests** (`src/Testing/Kcetas.IntegrationTests`): the whole API in memory with
  `WebApplicationFactory`, against a throwaway database `kcetas_test_<timestamp>_<random>` created on the local
  PostgreSQL server, migrated, and dropped at the end. They cover the acceptance scenarios in the PRD.

## Deployment

`docker compose up -d` runs:

| Service | Purpose |
|---|---|
| `db` | PostgreSQL 18 with a health check, published on `127.0.0.1:5432` |
| `pgadmin` | pgAdmin 4 on `127.0.0.1:5050` |
| `migrate` | the API image with `--migrate`, runs once after the database is healthy |
| `api` | the API on `127.0.0.1:8080`, starts after `migrate` succeeds |

The image is built in two stages (restore from project files first for layer caching) and runs on
`aspnet:10.0-noble-chiseled-extra`: no shell, non-root user, ICU included for Turkish formatting.

## Decisions and trade-offs

| Decision | Why | Cost |
|---|---|---|
| Modular monolith | One deployment and one transaction scope per module; boundaries still enforced by project references | Modules share a process and a database server |
| Schema per module, no cross-module FKs | Modules can evolve and move independently | Referential integrity across modules is enforced in code and by idempotent commands |
| Controllers use `DbContext` directly | Fewer layers; EF Core already is a unit of work and repository | Query code lives in controllers |
| Rules in domain methods + partial unique indexes | Rules are tested once; races are caught by the database | Some rules exist in two places (code check and index) |
| Transactional outbox | No lost or duplicated integration messages | Delivery is asynchronous |
| Audit via interceptor, written after commit | Zero code in modules, complete coverage | Not atomic with the business change |
| Parameters in a table | Business values change without a deployment | One small query per request that needs them |
| Documents in PostgreSQL | Transactional, backed up with the data, no file system permissions | Database size grows with files |

## Adding a module

1. Create `src/Modules/<Name>/` with `Kcetas.<Name>.csproj`, `Contracts/Kcetas.<Name>.Contracts.csproj` and
   `Test/Kcetas.<Name>.Tests.csproj`; add them to `Kcetas.slnx`.
2. Add a `DbContext` with `public const string Schema = "<name>";`, `HasDefaultSchema(Schema)` and the
   migrations history table in that schema.
3. Write `<Name>Module.AddXxxModule(this IMvcBuilder, string connectionString)`: register the `DbContext`
   with `AddInterceptors(sp.GetServices<IInterceptor>())` (audit) and the module's Contracts implementations.
4. Call it from `Program.cs` and reference the project from `Api.csproj`.
5. Add the initial migration from `src/Api`:
   `dotnet ef migrations add Initial<Name> --project ../Modules/<Name> --context <Name>DbContext --output-dir Infrastructure/Persistence/Migrations`.
6. Reference other modules only through their `Contracts` projects.
