# DonationHub

DonationHub is a donation management and crowdfunding REST API built with **ASP.NET Core**. The solution follows **Clean Architecture** and uses **CQRS with MediatR**, the **Result pattern**, centralized error handling, and automated unit testing.

## Architecture

The solution is organized into four projects under `src/`, with automated tests under `tests/`.

```text
DonationHub/
├── src/
│   ├── DonationHub.Api/
│   │   ├── Controllers/
│   │   ├── Exceptions/
│   │   ├── Shared/
│   │   └── ViewModels/
│   ├── DonationHub.Application/
│   │   ├── Abstractions/
│   │   ├── Behaviors/
│   │   ├── Features/
│   │   ├── Options/
│   │   └── Shared/
│   ├── DonationHub.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Exceptions/
│   │   ├── Interfaces/
│   │   ├── Primitives/
│   │   └── ValueObjects/
│   └── DonationHub.Infrastructure/
│       ├── Authentication/
│       ├── Identity/
│       ├── Interceptors/
│       ├── Migrations/
│       ├── Options/
│       ├── Persistence/
│       ├── Repositories/
│       └── Services/
├── tests/
│   ├── DonationHub.Application.Test/
│   └── DonationHub.Domain.Test/
├── DonationHub.slnx
└── README.md
```

### Project responsibilities

| Project | Responsibility |
|---|---|
| **Domain** | Business entities, value objects, enums, domain interfaces, and business rules. It has no dependency on the other application layers. |
| **Application** | Use cases organized as vertical slices, CQRS commands and queries, handlers, validators, abstractions, pipeline behaviors, and the Result pattern. |
| **Infrastructure** | Implements persistence, EF Core configurations and migrations, repositories, Unit of Work, Identity, authentication services, and database interceptors. |
| **Api** | HTTP entry point: controllers, request/response ViewModels, result-to-HTTP mapping, exception handling, and application configuration. |
| **Tests** | Unit tests for application behaviors and use cases, domain entities, and shared components. |

The dependency direction points inward: the Domain is independent, and outer layers implement or use abstractions defined by inner layers.

## Main design decisions

### CQRS and vertical slices

A **Command** represents an operation that changes application state; a **Query** retrieves data without changing state. Each use case is kept in its own feature slice, grouping its request, handler, validator, and related DTOs.

MediatR dispatches each request to its corresponding handler. This keeps controllers thin: they bind HTTP input, send a command or query, and translate the result into an HTTP response.

### Read/write separation

- **Writes** use the Repository and Unit of Work abstractions. This centralizes persistence operations and gives write use cases a consistent place to coordinate changes and saving.
- **Reads** can query through the DbContext (or an Application abstraction over it), using `AsNoTracking()` and projection with `Select()` to retrieve only the required data.

This avoids forcing read-only projections through a repository abstraction designed primarily around entity persistence. The trade-off is that query code is more closely shaped around the persistence model, so the Application layer should depend on an appropriate abstraction rather than directly referencing Infrastructure.

### Result pattern and exceptions

Expected application outcomes—such as validation failures, missing records, or concurrency conflicts—are represented as Result values rather than exceptions. The API maps these errors to the appropriate HTTP status and ProblemDetails response.

Exceptions remain appropriate for unexpected or exceptional situations, such as infrastructure failures or unhandled programming errors. The global exception handler logs the technical details and returns a sanitized response; internal exception details should not be exposed to API clients.

### MediatR pipeline behaviors and validation

Pipeline behaviors wrap request-handler execution. They can run cross-cutting logic before and/or after a handler, without duplicating that logic in every use case.

`ValidationBehavior` obtains the registered FluentValidation validators for the request and executes them before the handler. It collects validation failures and returns a failed response when any exist. In that case, it does **not** call `next`, so the handler is not executed. If validation succeeds, it calls `next` and allows the request to continue.

When multiple behaviors are registered, they form a nested pipeline. The registration order determines which behavior is outermost and which runs closer to the handler; the corresponding unwind/after-handler work runs in reverse order. The exact order should be checked in the application's MediatR registration.

Input-shape rules (required values, lengths, and formats) belong in validators. Business invariants belong in the Domain.

### Optimistic concurrency with RowVersion

Campaign updates use a `RowVersion` value so the API can detect when a client is editing an outdated version of a campaign.

The client sends the last version it received. The update flow compares it with the currently loaded campaign version and returns a concurrency-conflict error if they differ. EF Core should also configure the property with `IsRowVersion()` so the database checks the version at save time. If another update wins between loading and saving, EF Core reports a `DbUpdateConcurrencyException`, which should be translated into the campaign concurrency-conflict result (HTTP `409 Conflict`).

This is **optimistic** concurrency: simultaneous edits are allowed to proceed, and a conflict is detected when saving. It is suitable when collisions are relatively uncommon. **Pessimistic locking** is an alternative when contention is high or a workflow must reserve data while it is being processed; it can reduce conflicting writes but introduces lock contention, waiting, and possible deadlocks.

### Donations core (Sprint 3, DON-01 to DON-08)

| Method | Path | Access |
| --- | --- | --- |
| POST | `/api/v1/campaigns/{campaignId}/donations` | Donor, CampaignManager, Admin (rate-limit policy `donations`) |
| GET | `/api/v1/donations/mine` | Any authenticated user (own donations only, paged) |
| GET | `/api/v1/donations/{id}` | Owner or Admin. Another user's donation returns `404 Donation.NotFound`. |
| GET | `/api/v1/admin/donations` | Admin. Filters: `status`, `campaignId`, `donorId`, `from`, `to`; paged |
| POST | `/api/v1/admin/donations/{id}/mark-succeeded` | Admin. **Temporary stub, removed in Sprint 5.** |

**Life of a donation.** A donation starts as `Pending`. It ends as `Succeeded` or `Failed`, and both are final (invariant 8). The rules live in the entities:
- `Donation.Create` enforces invariant 3 (the campaign is Active and its EndDate is in the future) and invariant 4 (the amount is in range).
- `Donation.MarkSucceeded` / `MarkFailed` only work from `Pending`.
- `Campaign.CompleteIfGoalReached` enforces invariant 6 and never touches a final state.

Handlers pre-check with `CanAcceptDonation`, `IsAmountInRange` and `CanChangeStatus`, and return Result errors. The entity still throws a `DomainException` as the last line of defense.

**Amount range.** The limits come from `DonationOptions` (`MinAmount` 1.00, `MaxAmount` 10,000.00). **Both bounds are inclusive**, so 1.00 and 10,000.00 are accepted, while 0.99 and 10,000.01 return `422 Donation.AmountOutOfRange`. The validator does not check the range, because it is a business rule (422), not an input-shape error (400). Amounts are `decimal` and use the campaign's currency (one currency system-wide).

**Success flow in one transaction (DON-07).** `MarkDonationSucceededCommand` is an `ITransaction`, so the `TransactionBehavior` wraps it in one explicit database transaction:
1. The donation becomes `Succeeded`, with `CompletedAt` (from `TimeProvider`) and a `ReceiptNumber`.
2. `RaisedAmount += Amount`.
3. If `RaisedAmount >= GoalAmount`, the campaign becomes `Completed`.
4. Commit.

One `SaveChangesAsync` is already a transaction. An explicit one is needed here because the flow spans two database commands: an `ExecuteUpdateAsync` (which bypasses the change tracker) and a `SaveChangesAsync`. If anything fails, everything is rolled back, so the data is never half-updated.

**Concurrency-safe RaisedAmount (DON-08): atomic `ExecuteUpdateAsync`.** `CampaignRepository.IncreaseRaisedAmountAsync` sends one statement:
`UPDATE Campaigns SET RaisedAmount = RaisedAmount + @amount WHERE Id = @id`.
- The database performs the read-modify-write itself, so the "two requests read 100, both write 110" race cannot happen.
- The UPDATE's row lock is held until commit, which serializes concurrent success flows for the same campaign.
- The campaign is loaded *after* the update, so the `Completed` check uses the post-update value.
- *Trade-off vs. RowVersion + retry:* there are no `DbUpdateConcurrencyException` retries to write, and it behaves well under contention. The price is that the increment itself is a repository SQL update, not an entity method. The rule "RaisedAmount changes only when a donation moves to Succeeded" (invariant 5) is kept by the handler order: the donation transition must succeed first.
- This was verified against SQL Server: two simultaneous success flows (10 + 20) produced `RaisedAmount = 30` and two different receipts.

**Unique receipt numbers.** The format is `DN-{year}-{6-digit sequence}`, e.g. `DN-2026-000042`.
- The sequence comes from the SQL Server SEQUENCE `dbo.ReceiptNumbers` (`NEXT VALUE FOR`), so two requests can never get the same value.
- A filtered unique index on `Donations.ReceiptNumber` is a second line of defense.
- The sequence is global, so it does not restart every year; uniqueness still holds because the year is part of the string.
- Sequence values are not rolled back with a failed transaction, so gaps are possible but duplicates are not.

**Late payment.** If the payment succeeds after the campaign has expired or completed, the money is accepted and the donation is recorded as `Succeeded`, because the donor was already charged. The campaign keeps its final status, and a warning is logged with `ILogger`.

**Status codes.** Campaign not active or ended: `409 Campaign.NotActive`. Amount out of range: `422 Donation.AmountOutOfRange`. Not `Pending`: `409 Donation.InvalidState`. Another user's donation: `404 Donation.NotFound`. No token: `401`.

**Known limitation.** Donations of a soft-deleted campaign are hidden from the list endpoints, because the campaign query filter applies to the required navigation. `GET /donations/{id}` still returns them.

### Localization (Sprint 3, CMP-11)

Supported cultures are `en` (default) and `ar`. `UseRequestLocalization` picks one from the `Accept-Language` header, and a missing or unsupported header falls back to `en`. It is the first middleware, so the exception handler also sees the culture.

**Two separate problems.**
- *Stored data* (title, name, description) lives in `Ar` and `En` columns and is never translated. Public campaign and category endpoints return one language. Admin and manager endpoints return both.
- *Messages* (errors, validation, success) live in `src/DonationHub.Application/Resources`: `SharedResource.resx` is English and `SharedResource.ar.resx` is Arabic, with the same keys.

**Where messages are translated.** `Error` and `DomainException` only carry a code. `ResultMapper` and `GlobalExceptionHandler` look that code up when the response is built, so the Domain does not depend on localization. FluentValidation validators use the same localizer through `WithMessage(_ => localizer[key])`; the lambda matters, because it runs on each request.

**One source for the language.** Controllers pass `RequestLanguage` to queries. The response fields, the title search and the cache keys all use that value.

**Adding an error.** Add its code as a key in both `.resx` files. `SharedResourceTests` fails if a text is missing.

| Method | Path | Access |
| --- | --- | --- |
| GET | `/api/v1/categories`, `/api/v1/categories/{id}` | Public, one language |
| GET | `/api/v1/categories/admin`, `/api/v1/categories/admin/{id}` | Admin, both languages |

### CORS (Sprint 3)

One named policy (`CorsPolicyNames.Frontend`) applies to every endpoint. Its origins come from `Cors:AllowedOrigins`, bound to `CorsOptions` and validated on startup.

- **An empty or invalid list stops the application.** `appsettings.json` lists the usual local frontend ports. A deployed environment must replace them. Configuration merges arrays by index, so `Cors__AllowedOrigins__0=https://app.example.com` replaces only the first entry and the other localhost origins stay allowed; override every index.
- **Origins are exact:** `scheme://host[:port]`, with no wildcard, path or trailing slash.
- **Explicit methods and headers.** Methods: `GET`, `POST`, `PUT`, `DELETE`. Request headers: `Authorization`, `Content-Type`, `Accept-Language`. Exposed response headers: `Retry-After`, `Location`. An endpoint that needs another verb or header must add it to the policy.
- **No `AllowCredentials()`.** Tokens are sent in the `Authorization` header, not in cookies.
- **Pipeline order.** `UseCors` runs before authentication and rate limiting, because a preflight `OPTIONS` request has no token, and the browser can only read a `401` or `429` that carries CORS headers.

CORS is not server security. Only browsers enforce it; Postman and curl ignore it, so authentication and authorization still protect the API.

**Try it.** The first request returns `Access-Control-Allow-Origin`, the second does not:

```bash
curl -i -H "Origin: http://localhost:3000" http://localhost:3000/api/v1/categories
curl -i -H "Origin: https://evil.example" http://localhost:3000/api/v1/categories
```

### CancellationToken

The request cancellation token should be forwarded from the controller through MediatR, handlers, repositories, and EF Core asynchronous operations.

If it is forwarded, downstream operations that observe the token can stop work after the client disconnects or the request is cancelled. If it is not forwarded, the running database operation may continue even though the caller is no longer waiting for the response, wasting resources.

### TimeProvider

Handlers obtain the current time through the injected `TimeProvider` instead of directly calling `DateTime.UtcNow`. Tests can supply a controlled time provider, making date-dependent behavior—such as campaign end-date validation—repeatable and deterministic.

## Technology and package decisions

- **.NET 10** (`net10.0`).
- **MediatR 12.5.0** is pinned as `[12.5.0]` to prevent an automatic upgrade to version 13 or later, which has different commercial licensing terms.
- **FluentAssertions 7.0.0** is pinned because it uses the Apache 2.0 license; version 8 and later use a commercial license.
- **Moq 4.18.4** is pinned as specified by the project task guide.
- **FluentValidation** provides request validation.
- **EF Core with SQL Server** provides persistence.
- **xUnit** is used for unit testing.

Keep the pinned package versions unless a project maintainer or mentor approves a change.

## Build, test, and run

Run build and test commands from the **solution root directory** (the directory containing `DonationHub.slnx`).

### Build the solution

```bash
dotnet build
```

Builds the projects included in the solution and reports compilation errors.

### Run the tests

```bash
dotnet test
```

Builds and runs the test projects included in the solution, then reports the test results.

### Run the API

First, change the working directory to the API project:

```bash
cd src/DonationHub.Api
```

Then start the application:

```bash
dotnet run
```

The API uses the URLs configured by its active launch profile or application configuration. In Development, use the configured Scalar/OpenAPI endpoint to explore and test the endpoints.

## Unit testing

Tests follow the **Arrange – Act – Assert (AAA)** pattern. The test projects cover:

- Domain entity rules and state transitions.
- Application command validators.
- Command-handler outcomes and persistence interactions.
- MediatR pipeline behavior, including validation short-circuiting.

Dependencies such as repositories and time providers can be substituted in unit tests so the behavior can be tested independently. Tests should focus on application and domain behavior rather than testing EF Core itself or simple property getters.

Run the complete suite with:

```bash
dotnet test
```

## Error responses

Expected failures are mapped from the application's error type to an HTTP status code. Error responses use **RFC 9457 ProblemDetails** and include an application error `code` and request `traceId`. Validation responses can also include field-level errors.

Unexpected exceptions are handled centrally. Technical details are logged, while clients receive a generic server-error response without internal implementation details.

## Review notes: alternatives and trade-offs

| Decision | Alternative | Reason for the chosen approach / trade-off |
|---|---|---|
| Commands and Queries (CQRS) | One service method for reads and writes | Separates state changes from reads and gives each use case a focused handler; it adds more request/handler types. |
| Repository/UoW for writes; direct no-tracking query path for reads | Route every operation through repositories | Keeps write persistence coordinated while allowing efficient read projections; query code needs a suitable abstraction and can be more persistence-aware. |
| Result for expected failures | Throw exceptions for business outcomes | Makes expected failures explicit and avoids using exceptions for normal control flow; callers must handle and map results. |
| Exceptions for unexpected failures | Return Result for every possible failure | Preserves a clear distinction between expected outcomes and unexpected faults; unexpected exceptions still need centralized handling and logging. |
| Pipeline validation | Validate manually in each handler/controller | Centralizes cross-cutting validation and can stop invalid requests before handlers run; behavior order depends on registration. |
| Optimistic concurrency | Pessimistic locking | Avoids holding locks during ordinary edits and detects conflicts at update time; a conflicting client must handle/retry the update. |
| CancellationToken propagation | Start operations without forwarding cancellation | Allows downstream work to stop when the request is cancelled; every asynchronous boundary must forward the token. |
| TimeProvider | Direct calls to `DateTime.UtcNow` | Makes time controllable in tests; requires injecting and using the clock abstraction. |

For the implementation details, the code and dependency-injection registrations are the source of truth—especially for pipeline registration order and EF Core concurrency configuration.
