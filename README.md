# Advanced Ticket System

[![backend](https://github.com/HoangDucHiep/advanced-ticket-system/actions/workflows/backend.yml/badge.svg)](https://github.com/HoangDucHiep/advanced-ticket-system/actions/workflows/backend.yml)

A backend for **reserved-seat cinema booking**, built in ASP.NET Core (.NET 10) as a modular monolith on
PostgreSQL and Redis, with Stripe for payments.

The product is a vehicle. The real subject is the hard part of ticketing: **thousands of people competing
for the same seats at the same second**. The project is about getting that right and proving it, not
about the number of features.

> **Status: in progress.** Foundation (M0) and the walking skeleton (M1) are done, tested and deployed
> through CI/CD: sign up, browse, see the seat map, hold seats, pay with Stripe (test mode), get one ticket
> per seat. Correctness under contention (M2) comes next. The [roadmap](#roadmap) shows exactly what
> exists and what does not. Nothing below claims more than the code and tests on `main` show.

**Live API reference:** [tickets-api.hoanghiep.online/scalar/v1](https://tickets-api.hoanghiep.online/scalar/v1)
(OpenAPI document at [`/openapi/v1.json`](https://tickets-api.hoanghiep.online/openapi/v1.json)). Generated
from the code that is deployed, so it always matches the running API. Payments run in Stripe test mode: no
real money moves.

## What makes it interesting

**Every correctness claim comes with a test that fails without the mechanism.** "Handles concurrency"
means nothing. "This test goes red if you remove `FOR UPDATE`" does. Each of the 14 concurrency problems
in the design has a written mechanism, the alternatives that were rejected, and the test that must go
red when the mechanism is removed. Tests run against real Postgres and Redis (Testcontainers), never
mocks.

**Design before code, with the reasoning kept.** Requirements, domain model, architecture and 20
Architecture Decision Records were written and closed before the first module. Each decision records
why it was chosen *and why the alternatives were not*.

**Measure before optimizing.** The cache, rate limiter and admission control are planned *after* a k6
baseline without them, so the before / after numbers are real.

## Concurrency problems

Designed in [`docs/design/concurrency.md`](docs/design/concurrency.md). "Proven" means the test exists,
passes, and has been seen red with the mechanism removed.

| # | Problem | Mechanism | Status |
|---|---|---|---|
| 1 | Two buyers get the same seat | Lock seats in a global order, then a conditional `UPDATE` ([ADR-0002](docs/adr/0002-oversell-prevention.md)) | M1-04 |
| 2 | Holding n seats must be all-or-nothing | One database transaction across modules ([ADR-0005](docs/adr/0005-showtime-seat-aggregate.md), [ADR-0008](docs/adr/0008-cross-module-transaction.md)) | M1-04 |
| 3 | Deadlock when buyers want overlapping seats | Single global lock order | M2-01 |
| 4 | Hold expiry racing the payment webhook and a new buyer | Time-based expiry, takeover of expired holds, refund through outbox ([ADR-0006](docs/adr/0006-payment-expiry-refund-flow.md), [ADR-0015](docs/adr/0015-take-over-expired-holds.md)) | M2-06, M2-07 |
| 5 | Two requests with the same idempotency key | Key claimed inside the business transaction, failures kept by savepoint ([ADR-0011](docs/adr/0011-idempotency-in-business-transaction.md)) | M2-02 |
| 6 | Stolen refresh token reused | Rotation with strict reuse detection ([ADR-0014](docs/adr/0014-refresh-token-rotation-strict-reuse.md)) | M2-03 |
| 7 | Duplicate and out-of-order Stripe webhooks; refund exactly once | Dedupe by `event.id`, state machine, outbox | M1-05, M2-07 |
| 8 | Same QR ticket scanned twice | Primary key in the database only ([ADR-0013](docs/adr/0013-check-in-db-unique-only.md)) | M2-10 |
| 9 | Cache stampede on the seat map of a hot showtime | Two-level single-flight | M3-03 |
| 10 | Keeping the cached seat map fresh | Per-seat versioned overwrite through outbox ([ADR-0012](docs/adr/0012-seat-map-cache-per-seat-versioned.md)) | M3-03 |
| 11 | Hot sale exhausts the connection pool | Admission control in front of the pool | M3-02 |
| 12 | Rate limit across several instances | Token bucket in one atomic Redis Lua script | M3-04 |
| 13 | More than 10 seats per customer via parallel requests | Lock per (customer, showtime) ([ADR-0007](docs/adr/0007-per-customer-showtime-quota.md)) | M2-01 |
| 14 | Holding seats while the showtime is cancelled | `FOR KEY SHARE` on hold vs `FOR UPDATE` on cancel | M2-08 |

Already covered in the slices that are done:

- **Overlapping showtimes**: the rule "no two showtimes in one room within 15 minutes" is a Postgres
  exclusion constraint, not a check in code. One test writes straight to the database to show the
  constraint itself refuses the overlap; another sends parallel HTTP requests for the same slot and gets
  exactly one `201`, the rest `409`.
- **Duplicate registration**: parallel sign-ups with one email give one account. With the unique
  violation left untranslated, 19 of 20 parallel requests returned `500`.
- **Cross-module atomicity**: creating a showtime generates its seats in another module inside the same
  transaction; a failure halfway leaves neither the showtime nor any seat.
- **Layer rules**: architecture tests read IL and fail if a module's Application layer touches its
  Infrastructure or EF Core, or if a Domain layer touches a framework. Each rule has a self-test that
  feeds it a deliberately bad sample, and each was seen red against a deliberately broken module.

## Architecture

Six modules, one per bounded context, in one deployable. Each module owns its own Postgres schema and
`DbContext`; all modules share one connection and one transaction per request through a Unit of Work, so
a cross-module operation is a real ACID transaction, not a saga.

```mermaid
flowchart LR
    Inventory -- "event: showtime created" --> Scheduling
    Booking -- "hold / release / sold" --> Inventory
    Booking --> Scheduling
    Booking -- "create payment intent" --> Payment
    Ticketing -- "event: booking paid" --> Booking
    Ticketing --> Scheduling
    Payment -. "outbox + anti-corruption layer" .-> Stripe[(Stripe)]
```

An arrow `A → B` means module A references B's public `.Contracts` project. Every module may also
reference IdentityAccess's contracts (not drawn).

| Decision | Why |
|---|---|
| Modular monolith, not microservices | One transaction across modules is what makes seat holding correct and simple. Conditions to split a service are written down and tied to load-test numbers ([architecture.md, D10](docs/design/architecture.md)) |
| Modules talk through `.Contracts` projects only | Interfaces, in-transaction events, or outbox, chosen per use case ([ADR-0009](docs/adr/0009-module-communication.md)). The dependency graph has no cycles and is checked by tests |
| EF Core for writes, Dapper for reads, raw SQL on contested paths | One data-access layer per operation: EF for aggregates, Dapper for projections, hand SQL where the exact lock matters ([architecture.md, D7](docs/design/architecture.md)) |
| Business errors are `Result` values; every error leaving the API is `problem+json` | No exceptions for control flow; one error shape for clients ([ADR-0016](docs/adr/0016-result-and-problem-details.md)) |
| One handler per use case, explicit transaction, no mediator | The transaction boundary is visible in the code ([ADR-0017](docs/adr/0017-handler-per-use-case-no-mediator.md)) |

## Tech stack

| Area | Choice |
|---|---|
| Runtime and API | .NET 10, ASP.NET Core controllers, OpenAPI + Scalar |
| Data | PostgreSQL (schema per module), EF Core, Dapper, Redis |
| Auth | JWT bearer, roles read from the database on every request so revocation is immediate |
| Payments | Stripe PaymentIntent (test mode) and signed webhooks, deduplicated by event id; booking, seats and tickets change in one transaction |
| Tests | xUnit, Shouldly, Testcontainers (real Postgres and Redis), architecture tests on IL, concurrency test harness with barriers |
| Quality gates | .NET analyzers at `latest-recommended`, warnings as errors, `dotnet format` check in CI |
| Observability | Serilog JSON logs, correlation ID, liveness and readiness health checks; metrics and tracing planned (M3) |
| Delivery | GitHub Actions, images on GHCR tagged by commit SHA, Terraform, one EC2 instance with Docker Compose and Caddy (TLS), deploy through OIDC and SSM with automatic rollback, nightly `pg_dump` to S3 ([ADR-0020](docs/adr/0020-single-ec2-compose-deployment.md)) |

The demo runs on a single small EC2 instance. If the link above does not answer, the instance is paused to
save cost; the CI history and the tests show the same behaviour.

## Roadmap

| Milestone | Outcome | State |
|---|---|---|
| **M0 Foundation** | Domain and application primitives, persistence, error pipeline, auth, logging, test harness, CI/CD and deploy | Done |
| **M1 Walking skeleton** | Sign up → browse → see seat map → hold seats → pay → ticket | Done: the end-to-end test `J01_happy_path` pays through the real Stripe test mode |
| **M2 Correct under contention** | Every concurrency problem above proven by a test that fails without its mechanism | Planned |
| **M3 Measure, optimize, measure again** | k6 baseline, cache, rate limit, before / after report, Grafana dashboard | Planned |
| **M4 Launch** | Customer frontend, benchmark report | Planned |

Ticket-level plan: [`docs/plan/gate-d-implementation.md`](docs/plan/gate-d-implementation.md).

## Run it locally

Requirements: .NET SDK 10 and Docker.

1. Start Postgres and Redis: `./scripts/dev-up.ps1` (PowerShell) or `bash scripts/dev-up.sh`.
2. Copy `.env.example` to `.env` at the repository root and fill in the values (connection string, JWT
   signing key, Stripe test keys). It is the one place for local secrets; see
   [`backend/README.md`](backend/README.md).
3. Run the API: `dotnet run --project backend/src/Host/TicketSystem.Api`, then open `/scalar/v1` for the
   API reference.
4. Seed demo accounts, movies, rooms and a 100-seat showtime on sale: `./scripts/dev-seed.ps1` or
   `bash scripts/dev-seed.sh`.

Run the tests (Docker must be running): `cd backend && dotnet test`. Only the concurrency tests:
`./scripts/test-concurrency.ps1`.

## Repository map

| Path | Content |
|---|---|
| `backend/src/Modules/` | The six modules, each with `Domain/`, `Application/`, `Infrastructure/`, `Api/` |
| `backend/src/Shared/` | Building blocks with no domain terms: `Result`, base classes, Unit of Work, event bus |
| `backend/tests/` | Unit, integration, concurrency and architecture tests |
| `docs/prd/` | Requirements, explicit non-goals, user journeys, business rules |
| `docs/domain/` | Bounded contexts, aggregates, state machines, contracts between contexts |
| `docs/design/` | Architecture, data model, the 14 concurrency problems, API contract, coding conventions |
| `docs/adr/` | 20 Architecture Decision Records, including superseded ones |
| `infra/`, `deploy/` | Terraform for AWS, production Compose stack, deploy and backup scripts |

The design documents are written in Vietnamese with technical terms in English; code, tests and commit
messages are in English.
