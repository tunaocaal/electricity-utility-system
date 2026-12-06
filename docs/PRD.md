# Product Requirements Document — Kcetas Subscriber Management System

| | |
|---|---|
| **Status** | MVP backend implemented |
| **Type** | Internship / training project |
| **Domain** | Electricity distribution and retail sales (Türkiye) |
| **Scope of this document** | Backend API. Web and mobile clients are planned, not built. |

> This is a training project. It is **not** an official product of any distribution or retail company.
> Tariffs and tax rates are **simulation values**, external systems (GİB e-invoicing, ERP, SMS) are **mocks**,
> and all bundled data is **synthetic**.

---

## 1. Summary

An electricity distribution company manages the full life of a customer: the physical place where power is
used (the *consumption point*), the person or company using it (the *subscriber*), the *contract* between them,
the *meter* installed there, the *readings* taken from it, the *field work* needed to install, replace,
disconnect or reconnect meters, and finally the *invoice*, its *payment* and its submission to the tax authority.

Kcetas is a backend that models this chain end to end with the rules that make it hard in real life:
one open contract per point, consumption only between readings of the same meter installation, anomaly
review before billing, debt-based disconnection with a legal waiting period, protected customers, closing
invoices on termination, reliable delivery to external systems, personal data masking and a complete audit trail.

## 2. Goals and non-goals

### Goals

- Model the subscriber → point → contract → meter → reading → invoice → payment chain with correct state machines.
- Enforce the business rules in the domain, not in the UI, so every client gets the same behaviour.
- Make billing explainable: every invoice line can be recomputed by hand from the tariff and the readings.
- Never lose or duplicate an integration message (transactional outbox, idempotency keys).
- Protect personal data (KVKK): role-based masking, no personal data in integration payloads or audit values.
- Keep a complete, append-only audit log of every data change.
- Handle realistic volume: at least 500,000 rows of readings and invoices with fast queries.
- Support offline field devices: queued readings can be synced more than once without duplicates.

### Non-goals (MVP)

- Real EPDK tariffs, real tax rules, real GİB / ERP / SMS integrations.
- Real PDF generation (invoice and contract outputs are plain text or mock paths).
- Payment gateway integration (payments are recorded, not collected).
- Multi-rate tariffs (T1/T2/T3), pro-rata (partial period) billing, contract versioning.
- Customer self-service portal.

## 3. Users and roles

Every user is a staff member; customers do not sign in. Each user has exactly one role.

| Role | Responsibilities |
|---|---|
| **Admin** | Everything, including user management and parameters. |
| **Staff** | General record keeping. |
| **CustomerRepresentative** | Subscribers, consumption points, contract applications, complaints. Sees personal data. |
| **ContractOfficer** | Contract approval, security deposit, disconnection protection. Sees personal data. |
| **MeterReader** | Readings and field work order results. Sees personal data masked. |
| **FieldSupervisor** | Assigning, approving and cancelling work orders. |
| **BillingSpecialist** | Tariffs, invoice approval/cancellation, reading review, payments, invoice objections. |
| **IntegrationAdmin** | Monitoring and retrying integration messages. |
| **Auditor** | Reads everything, changes nothing. Sees personal data masked. |

## 4. Core concepts

| Concept | Description |
|---|---|
| **Consumption point** | A physical address where electricity is used. Has a system-wide unique code, a district, a consumer group and a contract power. Outlives tenants. |
| **Subscriber** | An individual (national id) or a company (tax number) with contact details and communication consents. |
| **Contract (subscription)** | A subscriber using the electricity at one point in their own name. |
| **Meter** | A device with a unique serial number and a multiplier; in stock, installed at one point, or removed. |
| **Reading** | An index read from a meter at a moment, with a type (initial, periodic, final, disconnection, replacement) and a source (manual, remote). |
| **Work order** | A field operation at a point: installation, replacement, removal, disconnection, reconnection, final reading. |
| **Invoice** | The charge for a contract's consumption between two readings, with separate lines. |
| **Tariff** | Unit prices and tax rates of a consumer group, valid from a date. |

## 5. Functional requirements

Requirement ids follow the original requirement document (ABN = subscription, SAH = field, FAT = billing,
ENT = integration, GUV = security, RAP = reporting). P1 = mandatory, P2 = recommended.

### 5.1 Subscribers, consumption points and contracts

| Id | Priority | Requirement | Status |
|---|---|---|---|
| ABN-REQ-01 | P1 | Create subscribers and distinguish individuals from companies. National id / tax number check digits are validated and unique. | Done |
| ABN-REQ-02 | P1 | Consumption points have a unique code (from an external system or generated). | Done |
| ABN-REQ-03 | P1 | At most one open contract per consumption point. | Done (partial unique index) |
| ABN-REQ-04 | P1 | The security deposit must be settled before a contract is activated. | Done |
| ABN-REQ-05 | P2 | A contract document can be produced (mock document). | Done (plain text, archived) |
| ABN-06 | P1 | Termination opens a final reading work order; its completion issues a closing invoice. | Done |
| ABN-07 | P1 | A contract cannot start before the point's connection approval. | Done |
| ABN-02 | P1 | A contract can only be activated with an installed meter and a valid start reading. | Done |

**Consumption point lifecycle:** `PendingConnection → Connectable → Active ⇄ Passive`, any non-active state `→ Closed`.
A point cannot be closed while it has an open contract, an open work order or an unpaid invoice.

**Contract lifecycle:** `AwaitingDeposit → AwaitingActivation → Active ⇄ Suspended`, any state `→ Terminated`.

### 5.2 Meters, readings and field work

| Id | Priority | Requirement | Status |
|---|---|---|---|
| SAH-REQ-01 | P1 | Create, assign, start, complete, fail and cancel work orders and record the field result. | Done |
| SAH-REQ-02 | P1 | A reading stores the previous index, the new index, type, source and validation status. | Done |
| SAH-REQ-03 | P1 | Replacement requires the old meter's final index and the new meter's initial index. | Done |
| SAH-REQ-04 | P1 | Disconnection requires the disconnection index and the result. | Done |
| SAH-REQ-05 | P2 | Offline queue and synchronisation for the mobile field app. | Done (`POST /sync/readings`, idempotent by client id) |
| SAH-01 | P1 | Disconnection only with overdue debt, a warning sent and the waiting period passed. | Done |
| SAH-04 | P1 | Reconnection for debt only after payment. | Done |
| SAH-06 | P1 | The disconnection-reconnection fee is added to the next invoice. | Done |
| SAH-07 | P1 | Protected customers: disconnection blocked or requires supervisor approval. | Done |

Reading rules:

- Consumption = (new index − previous index) × multiplier, **only between readings of the same installation**.
- A reading cannot be lower than the previous one, in the future, or before the meter was installed.
- A periodic reading with zero consumption or more than *N* × the usual daily consumption is an **anomaly**
  and waits for review; only approved readings are billed.
- A meter can be unreadable (premises locked, no access, broken, dog); the reason is recorded.
- Field photos and reports can be attached; photos can be made mandatory for physical work orders.

### 5.3 Billing, payments and collections

| Id | Priority | Requirement | Status |
|---|---|---|---|
| FAT-REQ-01 | P1 | Calculate the period invoice from approved readings and the tariff. | Done |
| FAT-REQ-02 | P1 | Energy, distribution, service charges and taxes on separate lines. | Done |
| FAT-REQ-03 | P1 | Approval creates the integration outbox record in the same transaction. | Done |
| FAT-REQ-04 | P1 | A sent invoice cannot be changed; cancellation sends a cancellation notice. | Done |
| — | P1 | Unique invoice numbers (`KC` + year + sequence). | Done |
| — | P1 | Payments (partial allowed, no overpayment, bank reference unique). | Done |
| — | P1 | Overdue invoices get a mandatory disconnection warning (SMS) once. | Done |
| — | P2 | Field print log: to whom, when, which device, which channel; reason for reprints. | Done |

Calculation (all simulation values):

```
energy           = kWh × energy unit price
distribution     = kWh × distribution unit price
consumption tax  = (energy + distribution) × rate
service charges  = unbilled charges of the contract (e.g. reconnection fee)
VAT              = (energy + distribution + consumption tax + service charges) × rate
total            = sum of the lines, each rounded to the cent (half away from zero)
```

### 5.4 Integrations

| Id | Requirement | Status |
|---|---|---|
| ENT-01 | Idempotency key per invoice + target + event; duplicates are recognised by the receiver. | Done |
| ENT-02 | Every send is traceable by a correlation id. | Done |
| ENT-03 | Retry with exponential backoff, a configurable maximum, then manual intervention. | Done |
| ENT-04 | Integration payloads contain no personal data beyond what is printed on the invoice. | Done |
| ENT-05 | Mock scenarios: success, schema error, recipient not found, timeout, duplicate. | Done |

Targets: GİB e-Invoice (corporate recipients), GİB e-Archive (individuals), ERP.

### 5.5 Complaints and documents

- Invoice objections, reading objections and general consumer complaints, with a response deadline,
  review, decision (justified / rejected) and a mandatory notice to the subscriber.
- Only one open objection per invoice or reading.
- Documents (photos, field reports, identity documents, generated contracts) attached to subscribers,
  contracts, work orders or readings. File type is detected from content; personal documents can only be
  downloaded by roles with personal data rights.

### 5.6 Reporting

| Report | Endpoint |
|---|---|
| Active subscribers and consumption points | `GET /reports/subscriptions` |
| Readings, unreadable meters and reasons, anomalies | `GET /reports/readings` |
| Work order status and field staff performance | `GET /reports/work-orders` |
| Consumption, amount, collections, printed/not printed per period | `GET /reports/billing` |
| Disconnection candidates (debt) | `GET /reports/billing/disconnection-candidates` |
| Integration errors and retries | `GET /reports/billing/integrations` |
| Critical operations (audit) | `GET /reports/audit` |

### 5.7 Parameters

Operating values are read from a parameter table, not from code, and can be changed by an Admin at runtime:
invoice due days, disconnection waiting period (business days), reconnection fee, anomaly factor,
integration retry limit, mandatory field photos, complaint response days.

## 6. Non-functional requirements

### Security

- JWT access tokens (15 min) and rotating refresh tokens (7 days, stored hashed, reuse revokes all sessions).
- Account lockout after 5 failed sign-ins (15 min) with responses that do not reveal whether an email exists.
- Per-IP rate limiting on the sign-in endpoints.
- Central role-based policies; the Auditor role is enforced read-only by a global filter.
- Errors as RFC 9457 ProblemDetails; no internal details outside development.

### Privacy (KVKK)

- National id, tax number, phone, email and addresses are masked for roles without personal data rights.
- Personal data is masked in the audit log; secrets are never logged.
- Notification logs store masked recipients.
- **Demo mode** (default): creating a subscriber requires an explicit "this is synthetic data" confirmation,
  records are marked synthetic, and every response carries a warning header.

### Auditability

- Every insert, update and delete in every module is logged with user, time, IP, trace id and old/new values.

### Reliability

- Cross-module writes are idempotent (work order id, client id, idempotency keys), so retries are safe.
- Integration messages are written in the same transaction as the business change (outbox) and delivered
  by a background worker that is safe to run in several instances (`FOR UPDATE SKIP LOCKED`).

### Performance

- Target: list and report endpoints under 200 ms with ~2 million rows (measured: 3–130 ms).
- Indexes for every list filter, period reports and the overdue scan; trigram index for name search;
  keyset pagination for invoices.
- A demo data generator loads 25,000 subscribers (~2.2 million rows) in about 20 seconds.

### Operability

- One command to start everything with Docker; a `--migrate` mode for deployments.
- `GET /health` checks the API and the database.
- Configuration through environment variables only.

## 7. Acceptance scenarios

Covered by the integration test suite against a real PostgreSQL database:

1. Roles and masking: a meter reader sees a masked national id, a customer representative sees it in full.
2. Demo mode rejects a subscriber without the synthetic data confirmation.
3. New subscription: installation work order → contract activation → reading → invoice (150 kWh = 499.96 TRY)
   → approval → two outbox messages → sent to GİB.
4. Disconnection and reconnection: refused without debt → overdue → warning → waiting period → disconnection
   → reconnection refused until payment → payment → reconnection → fee on the next invoice.
5. Termination → final reading work order → closing invoice for the remaining consumption.
6. Offline sync: the same batch sent twice creates one reading.
7. Auditor can read reports but cannot write.
8. Parameters: only Admin can change them, within range; the due date follows the parameter.
9. Documents: owner checks, type detection, personal document download rule, mandatory photo rule.
10. Contract document is generated, archived and restricted to personal data roles.
11. Complaints: ownership checks, one open objection per invoice, review, decision and notice.

## 8. Out of scope and future work

- Web back-office (planned) and mobile field app (planned; the sync API is ready).
- Multi-rate (T1/T2/T3) and pro-rata billing, contract versioning (ABN-08).
- Real PDF output, real GİB / ERP / SMS providers, payment gateway.
- Import/export with external systems (PYS / ERP files).
- Production concerns: audit log partitioning and retention, object storage for documents,
  approximate counts for very large lists.
