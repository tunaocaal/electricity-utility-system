# Kcetas

A subscriber management system for an electricity company, rebuilt from scratch to stay fast with millions of rows.

It follows a customer from the first contract to the last invoice: meters, readings, field work, billing, payments and disconnections. It is a backend API, built with .NET 10 and PostgreSQL.

## Why I built it

In the summer of 2026 I did my internship at KCETAŞ, the electricity distributor of Kayseri. The subscriber management system we worked on there was fine with a little data, but became unstable when we loaded a lot of it.

So I rebuilt the whole system by myself, starting from an empty folder, and designed it for performance from the first day: large lists come in small pages, and the heavy queries have their own indexes.

![Old and new API when ten people open the invoice list. Waiting time: 4,129 ms and 23 ms. Data sent per request: 166 MB and 0.03 MB. Memory used: 2.2 GB and 0.6 GB](docs/images/old-vs-new.png)

The old mobile app asked for the invoice list without pages, so the API loaded all 275,000 invoices into memory for every request. With ten requests at a time it ran out of memory, and 2 of 20 requests failed. The new API only ever sends one page.

## What I did differently

| | Old system | This project |
|---|---|---|
| **Lists** | Some load the whole table | Every large list comes in small pages |
| **Invoice order** | Sorts every invoice for each request | Reads the newest ones straight from an index |
| **Name search** | Checks every subscriber | Uses a text search index |
| **Code** | One project, all tables together | 11 separate modules, each with its own tables |

The old API could also send single pages. Even then, the new one is faster:

![Waiting time for the same single page. Invoice list: 336 ms in the old API and 39 ms in the new one. Subscriber search: 68 ms and 24 ms](docs/images/same-page.png)

How I measured this, and where the new API is not faster, is in the [benchmark](docs/BENCHMARK.md).

## How it works

```mermaid
flowchart LR
    A[Contract] --> B[Meter installed]
    B --> C[Monthly reading]
    C --> D[Invoice]
    D --> E{Paid?}
    E -- Yes --> C
    E -- No --> F[Warning SMS]
    F --> G[Disconnection]
    G -- Debt paid --> H[Reconnection]
    H --> C
```

- **Strange readings wait for a person.** A reading that is far too high is checked before it becomes an invoice.
- **Invoices are not lost or sent twice.** If the tax office or the accounting system is down, the API tries again later.
- **Field workers can be offline.** Readings are saved on the device and sent later, without duplicates.
- **Personal data is hidden** from everyone whose job doesn't need it.
- **Every change is recorded**, with who made it and the old and new values.

The SMS, tax office and accounting connections are simulated, and so are the prices and all customer data.

## Project structure

The API is a modular monolith: it runs as one application, but the code is split into 11 modules. Each module has its own tables, and can only use another module through a small public interface.

```
apps/backend/src/
├── Api/                 starts the application and connects the modules
├── Modules/
│   ├── Subscriptions/   subscribers, addresses and contracts
│   ├── Meters/          meters, readings and offline sync
│   ├── Billing/         prices, invoices and payments
│   ├── WorkOrders/      jobs for field workers
│   ├── Complaints/      objections and complaints
│   ├── Documents/       photos, reports and contract files
│   ├── Notifications/   SMS and email
│   ├── Auth/            users, roles and sign-in
│   ├── Audit/           the record of every change
│   ├── Locations/       provinces and districts
│   └── Settings/        values an admin can change, such as fees
├── Testing/             integration tests on a real PostgreSQL database
└── Tools/DevSeed/       creates the demo data
```

The modules are organized the same way inside:

| Folder | What is in it |
|---|---|
| `Domain/` | The business rules |
| `Features/` | The endpoints, grouped by what they do |
| `Infrastructure/` | Database access and background jobs |
| `Contracts/` | What other modules are allowed to use |
| `Integration/` | The code behind those contracts |
| `Test/` | Unit tests |

Audit and Complaints have no `Contracts/` or `Integration/`, because no other module uses them. The [architecture guide](docs/ARCHITECTURE.md) explains the details.

## The shared development server

During the internship, the whole team worked against one shared server, so the web and mobile apps all used the same API and the same database. I set up and managed this server:

- **Docker Compose** ran PostgreSQL, pgAdmin and the backend together.
- **A GitHub deploy key** gave the server its own access to the code, without using anyone's personal account.
- **The network was limited.** The team could reach the API and pgAdmin, but the database port was closed to other computers.

This project also runs with Docker Compose, but only on your own computer.

## Run it

You need [Docker](https://www.docker.com/).

1. Copy `.env.example` to `.env`. Fill in the database, pgAdmin and admin logins, and a `JWT_SECRET` of at least 32 characters.
2. Run `docker compose up -d`.
3. Open http://localhost:8080/scalar to see and try all 81 endpoints. Sign in with `POST /auth/login` and your admin login.

Docker Compose starts three services:

| Service | What it is | Address |
|---|---|---|
| `db` | PostgreSQL 18, the database | `localhost:5432` |
| `pgadmin` | pgAdmin 4, to look at the database in a browser | http://localhost:5050 |
| `api` | The .NET 10 backend | http://localhost:8080 |

Before the backend starts, a fourth container called `migrate` creates the tables and then stops. All three services can only be reached from your own computer. To connect from pgAdmin, use `db` as the host name.

To fill it with 2 million rows of demo data, which takes about 20 seconds, you also need the [.NET 10 SDK](https://dotnet.microsoft.com/download):

```bash
cd apps/backend
dotnet run --project src/Tools/DevSeed
```

## Read more

| Document | What is in it |
|---|---|
| [Requirements](docs/PRD.md) | What the system has to do, and for whom |
| [Architecture](docs/ARCHITECTURE.md) | The modules, the main flows and why I chose them |
| [Benchmark](docs/BENCHMARK.md) | All measurements, old against new |
| [Development](docs/DEVELOPMENT.md) | Settings, project structure, tests and migrations |

## License

Copyright (c) 2026 tunaocaal. All rights reserved. You can read the code here, but not use, copy or change it. See [LICENSE](LICENSE).

This is my own project, not an official KCETAŞ product.
