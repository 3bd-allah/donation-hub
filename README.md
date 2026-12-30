# DonationHub

DonationHub is a donation management and crowdfunding REST API built with **ASP.NET Core (.NET 10)**. It uses **Clean Architecture** with vertical slices, **CQRS with MediatR**, the **Result pattern**, SQL Server, and Redis.

## Contents

- [Getting started](#getting-started)
- [Try it](#try-it)
- [Endpoints](#endpoints)
- [Configuration](#configuration)
- [Project structure](#project-structure)
- [Technical decisions](#technical-decisions)
- [Error responses](#error-responses)
- [Testing](#testing)
- [Packages](#packages)
- [What each sprint added](#what-each-sprint-added)
- [Known limitations](#known-limitations)

## Getting started

Run every command from the **solution root**, the folder that contains `DonationHub.slnx`.

### 1. Install the prerequisites

| Tool | Used for |
| --- | --- |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Building and running. A newer SDK also works if the ASP.NET Core 10 runtime is installed. |
| SQL Server | The database. The default connection string uses the local default instance (`.`) with Windows authentication. |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Running Redis. Docker must be running before step 3. |

### 2. Get the code

```bash
git clone https://github.com/3bd-allah/donation-hub.git
cd donation-hub
```

### 3. Start Redis in Docker

The first time, create the container:

```bash
docker run -d --name redis -p 6379:6379 redis:alpine
```

Every time after that, start the existing one:

```bash
docker start redis
```

Check it with `docker ps`. `docker logs redis` should show `Ready to accept connections`. Stop it with `docker stop redis`.

> If Redis is not running, the API still works. It reads from the database and logs a warning, but each cached endpoint is slower because it waits for Redis to time out first.

### 4. Set the secrets

Secrets are never stored in `appsettings.json`. Set them once with `dotnet user-secrets`:

```bash
dotnet user-secrets set "Jwt:Secret" "<random string of at least 32 characters>" --project src/DonationHub.Api
dotnet user-secrets set "SeedAdmin:Email" "<admin email>" --project src/DonationHub.Api
dotnet user-secrets set "SeedAdmin:Password" "<admin password>" --project src/DonationHub.Api
dotnet user-secrets set "SeedAdmin:FullName" "<admin name>" --project src/DonationHub.Api
dotnet user-secrets set "SeedTestUsers:DonorPassword" "<donor password>" --project src/DonationHub.Api
dotnet user-secrets set "SeedTestUsers:CampaignManagerPassword" "<manager password>" --project src/DonationHub.Api
```

> **Each password needs 8+ characters, an upper-case letter, a lower-case letter, a digit and a special character** such as `!` or `@`. Without the special character the user is created, but login rejects the password.

If your SQL Server is not the local default instance, override the connection string too:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project src/DonationHub.Api
```

### 5. Create the database

**In Development there is nothing to do.** On startup the API creates the database, applies all migrations, and seeds the data.

To apply migrations by hand instead:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/DonationHub.Infrastructure --startup-project src/DonationHub.Api
```

To add a migration after changing an entity:

```bash
dotnet ef migrations add <Name> --project src/DonationHub.Infrastructure --startup-project src/DonationHub.Api
```

### 6. Run the API

```bash
dotnet run --project src/DonationHub.Api
```

Open **http://localhost:5119/scalar/v1**. For HTTPS (`https://localhost:7170`), add `--launch-profile https`.

### Next time

```bash
docker start redis
dotnet run --project src/DonationHub.Api
```

### Seeded data (Development only)

- **Roles:** Admin, CampaignManager, Donor.
- **Admin:** from your `SeedAdmin` secrets.
- **Test users:** `manager@test.com` (CampaignManager) and `user@test.com` (Donor). Their passwords come from your `SeedTestUsers` secrets.
- **Categories:** Health, Education, Relief, Orphans, Environment.
- **One active campaign:** "Test Health Campaign", owned by the admin.

### Troubleshooting

| Problem | Fix |
| --- | --- |
| `OptionsValidationException` on startup | A setting is missing or invalid. The message names it. Check step 4. |
| Cannot connect to SQL Server | Start SQL Server, or override `ConnectionStrings:DefaultConnection`. |
| Log shows `Cache read failed` | Redis is not reachable. Run `docker start redis`. |
| `docker run` says the name `redis` is already in use | The container exists. Run `docker start redis`. |
| Login of a seeded user returns `400 Validation.Failed` | The password breaks the rule in step 4. Fix it as in the next row. |
| A changed seed password does not work | Seeding never updates an existing user. Set a new email for that user (`SeedAdmin:Email`, `SeedTestUsers:DonorEmail` or `SeedTestUsers:CampaignManagerEmail`), or recreate the database. |

## Try it

**Call a protected endpoint in Scalar**

1. Send `POST /api/v1/auth/login` with an email and password.
2. Copy `data.accessToken` from the response.
3. Paste it into the **Bearer** authentication field.
4. Send `GET /api/v1/auth/me`. It returns `200` with the token and `401` without it.

**Make a donation from start to finish**

1. `GET /api/v1/campaigns` and copy a campaign `id`.
2. Log in as the donor and send `POST /api/v1/campaigns/{campaignId}/donations` with `{ "amount": 25.00 }`. The donation is `Pending`.
3. Log in as the admin and send `POST /api/v1/admin/donations/{id}/mark-succeeded`.
4. `GET /api/v1/donations/{id}` as the donor shows `Succeeded` and a receipt number.
5. `GET /api/v1/campaigns/{campaignId}` shows the new `raisedAmount` immediately, because the cache was evicted.

**Check the other features**

| Feature | Request | Expected |
| --- | --- | --- |
| Localization | Any failing request with `Accept-Language: ar`, `en`, `fr`, and no header | Arabic, English, English, English |
| Ownership | `DELETE` the admin's campaign as `manager@test.com` | `404`, the same as for an unknown id |
| Concurrency | Update a campaign with an old `rowVersion` | `409 Campaign.ConcurrencyConflict` |
| Rate limiting | More than 10 logins in one minute | `429 Common.RateLimited` |

**CORS.** The first response has `Access-Control-Allow-Origin`, the second does not:

```bash
curl -i -H "Origin: http://localhost:3000" http://localhost:5119/api/v1/categories
curl -i -H "Origin: https://evil.example" http://localhost:5119/api/v1/categories
```

In Windows PowerShell, use `curl.exe` instead of `curl`.

## Endpoints

All paths start with `/api/v1`.

### Authentication and staff

| Method | Path | Access |
| --- | --- | --- |
| POST | `/auth/register` | Public |
| POST | `/auth/login` | Public |
| POST | `/auth/refresh` | Public |
| POST | `/auth/logout` | Authenticated |
| GET | `/auth/me` | Authenticated |
| POST | `/admin/staff` | Admin. Creates a user with the given role. |

### Categories

| Method | Path | Access |
| --- | --- | --- |
| GET | `/categories`, `/categories/{id}` | Public, one language |
| GET | `/categories/admin`, `/categories/admin/{id}` | Admin, both languages |
| POST | `/categories` | Admin |
| PUT, DELETE | `/categories/{id}` | Admin |

### Campaigns

| Method | Path | Access |
| --- | --- | --- |
| GET | `/campaigns` | Public. Active campaigns, paged. |
| GET | `/campaigns/success-stories` | Public. Completed campaigns, paged. |
| GET | `/campaigns/{id}` | Public. Active campaigns only. |
| GET | `/campaigns/mine` | CampaignManager. Own campaigns in every status, both languages, paged. |
| GET | `/campaigns/staff/{id}` | Owner or Admin. Both languages, with `rowVersion`. |
| GET | `/campaigns/admin`, `/campaigns/success-stories/admin` | Admin. Both languages, paged. |
| POST | `/campaigns` | CampaignManager, Admin |
| PUT, DELETE | `/campaigns/{id}` | Owner or Admin |

### Donations

| Method | Path | Access |
| --- | --- | --- |
| POST | `/campaigns/{campaignId}/donations` | Donor, CampaignManager, Admin |
| GET | `/donations/mine` | Authenticated. Own donations only, paged. |
| GET | `/donations/{id}` | Owner or Admin |
| GET | `/admin/donations` | Admin, paged |
| POST | `/admin/donations/{id}/mark-succeeded` | Admin. **Temporary stub, removed in Sprint 5.** |

### Paging, filtering and sorting

| Parameter | Works on | Notes |
| --- | --- | --- |
| `page` | All paged lists | Default 1. Lower values become 1. |
| `pageSize` | All paged lists | Default 20. Always kept between 20 and 50. |
| `sortBy`, `descending` | All paged lists | Campaigns: `end_date`, `raised_amount`. Donations: `amount`, `created_at`. Anything else sorts by newest first. |
| `search` | Campaign lists | Public lists search the title in the request language. Admin and manager lists search both titles. |
| `categoryId` | Campaign lists | |
| `status` | `/campaigns/mine` and donation lists | The other campaign lists have a fixed status. |
| `campaignId`, `donorId`, `from`, `to` | `/admin/donations` | |

Paged data has this shape: `{ items, pageNumber, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage }`.

## Configuration

Values come from `appsettings.json`, then user-secrets (Development), then environment variables. Later sources win. In environment variables, replace `:` with `__`, for example `Jwt__Secret`.

| Section | Keys | Secret? |
| --- | --- | --- |
| `ConnectionStrings` | `DefaultConnection`, `Redis` (as `host:port`, without `http://`) | If it contains a password |
| `Jwt` | `Secret`, `Issuer`, `Audience`, `ExpiryMinutes` (15), `RefreshTokenExpiryDays` (7) | `Secret` |
| `SeedAdmin` | `Email`, `Password`, `FullName` | Yes |
| `SeedTestUsers` | `DonorEmail` (user@test.com), `CampaignManagerEmail` (manager@test.com), `DonorPassword`, `CampaignManagerPassword` | The passwords. Development only. |
| `Donation` | `MinAmount` (1), `MaxAmount` (10000), `PendingTimeoutMinutes` (30), `DefaultCurrency` (USD) | No |
| `Cache` | `AbsoluteMinutes` (15), `SlidingSeconds` (120) | No |
| `RateLimit` | `Global` (100), `AuthMaxRequests` (10), `DonationsMaxRequests` (20) | No |
| `Cors` | `AllowedOrigins` | No |

Each section is bound to an options class with `ValidateOnStart()`, so a missing or invalid value stops the application instead of failing on a later request. `SeedTestUsers` is the exception: it is checked when the seeder runs, so only Development needs it.

## Project structure

```text
DonationHub/
├── src/
│   ├── DonationHub.Api/             Controllers, ViewModels, Filters, Cors, RateLimiting, Localization, Exceptions
│   ├── DonationHub.Application/     Features (vertical slices), Behaviors, Abstractions, Options, Resources (.resx)
│   ├── DonationHub.Domain/          Entities, ValueObjects, Enums, Exceptions
│   └── DonationHub.Infrastructure/  Persistence, Cache, Repositories, Migrations, Authentication, Authorization, Interceptors
├── tests/
│   ├── DonationHub.Application.Test/
│   └── DonationHub.Domain.Test/
└── DonationHub.slnx
```

| Project | Responsibility | Depends on |
| --- | --- | --- |
| **Domain** | Entities, value objects and business rules. No package references. | Nothing |
| **Application** | Commands, queries, handlers, validators, pipeline behaviors and abstractions. | Domain |
| **Infrastructure** | EF Core, Identity, Redis, tokens and authorization handlers. | Application, Domain |
| **Api** | HTTP entry point and composition root. | Application, Infrastructure |

## Technical decisions

### Summary

| Decision | Alternative | Why, and what it costs |
| --- | --- | --- |
| Clean Architecture with vertical slices | One project with technical folders | Business rules do not depend on EF Core or HTTP, and a use case lives in one folder. Costs more projects and files. |
| CQRS with MediatR | Service classes | One focused handler per use case, and shared behaviors. Costs more types and an indirection. |
| Repository + Unit of Work for writes, no-tracking projections for reads | One path for everything | Writes are coordinated in one place and reads stay light. Two styles to learn. |
| Result for expected failures | Exceptions | Failures are visible in the signature. Every caller must handle them. |
| Soft delete in an interceptor | Setting `IsDeleted` in each handler | Cannot be forgotten. Bulk `ExecuteDelete` bypasses it. |
| Hashed refresh tokens with rotation | Storing the plain token | A database leak exposes no usable token, and a used token cannot be replayed. Costs a database write per refresh. |
| Optimistic concurrency on campaign edits | Pessimistic locks | No locks held while a user edits. The second writer must reload. |
| Atomic `UPDATE` for `RaisedAmount` | RowVersion with retry | No lost updates and no retries. The increment bypasses the entity. |
| Database sequence for receipts | `MAX + 1`, counter table | Unique without waiting. Gaps are possible. |
| Group versions for cache invalidation | Tracking or scanning keys | One write invalidates every list page. Old entries stay until they expire. |
| `404` for another user's resource | `403` | Does not reveal that the id exists. Slightly harder to debug. |
| `TimeProvider` | `DateTime.UtcNow` | Tests control the clock. One more dependency to inject. |

### Writes through Repository and Unit of Work, reads without tracking

**Writes** load an entity through `IBaseRepository<T>`, call its methods so the domain rules run, and are saved once by the pipeline through `IUnitOfWork`.

**Reads** need no change tracking or domain rules. They use `AsNoTracking()` and project straight to a DTO with `Select()`, so SQL Server returns only the needed columns.

The Application layer must not reference `AppDbContext`, so query handlers get their no-tracking `IQueryable` from `IBaseRepository<T>.GetAll()`. The alternative was a separate `IAppDbContext` interface. Reusing the repository avoids another abstraction, but the interface now serves both reads and writes.

### Pipeline behaviors

Behaviors wrap each handler, from the outside in:

1. **`ValidationBehavior`** runs the FluentValidation validators. On failure the handler is never called.
2. **`CacheEvictionBehavior`** runs the recorded evictions after a command has succeeded.
3. **`TransactionBehavior`** wraps `ITransaction` requests in a database transaction, and commits or rolls back.
4. **`SaveChangesBehavior`** saves once after a successful command that is not in a transaction.

The order matters: eviction is outside the transaction, so it always runs after the commit.

Validators check the shape of the input (required, length, format). Business rules belong to the entities.

### Authentication

- The access token is a short-lived JWT with the user id, email and roles.
- The refresh token is 64 random bytes. The client gets it once, and only its SHA-256 hash is stored.
- A token that is not valid Base64 returns `400 Validation.Failed` before any database call. An unknown, expired or revoked token returns `401 Auth.RefreshTokenInvalid`.
- Each refresh revokes the old token (`RevokedAt`) and links it to the new one (`ReplacedByTokenId`), in one transaction.
- An unknown email and a wrong password return the same `401 Auth.InvalidCredentials`, so nobody can discover which emails are registered.

### Resource-based authorization

A role says what kind of user this is, not whether this campaign is theirs. There are two checks:

1. The endpoint requires the right role. No token returns `401`.
2. The handler loads the campaign or donation and checks ownership through `IAuthorizationService`. An Admin always passes.

An attribute cannot do the second check, because it runs before the resource is loaded. The owner id always comes from the token, never from the request. A failed ownership check returns the same `404` as a missing id.

### Optimistic concurrency on campaign edits

The client sends back the last `rowVersion` it received. If the campaign has changed since then, the handler returns `409 Campaign.ConcurrencyConflict`. The column is also an EF Core concurrency token (`IsRowVersion()`), so the database rejects a write that slips in between loading and saving.

Edits to one campaign rarely collide, so detecting a conflict is cheaper than locking the row.

### Donations

**States.** A donation starts as `Pending` and ends as `Succeeded` or `Failed`. Both are final. Handlers check the rules first and return Result errors. The entity still throws if a rule is broken, as the last line of defense.

**Amount range.** The limits come from `DonationOptions`. **Both bounds are inclusive:** 1.00 and 10,000.00 are accepted, while 0.99 and 10,000.01 return `422 Donation.AmountOutOfRange`. This is a business rule, so it is not in the validator. Amounts are `decimal`, never `double`.

**Success flow.** `MarkDonationSucceededCommand` runs in one transaction:

1. The donation becomes `Succeeded`, with `CompletedAt` and a `ReceiptNumber`.
2. The amount is added to the campaign's `RaisedAmount`.
3. If the goal is reached, the campaign becomes `Completed`.
4. Commit.

One `SaveChangesAsync` is already a transaction. An explicit one is needed here because the flow also uses `ExecuteUpdateAsync`, which runs immediately and separately. If any step fails, everything is rolled back.

**Late payment.** If a payment succeeds after the campaign ended or completed, it is still recorded and added, because the donor was already charged. The campaign keeps its final status, and a warning is logged.

### Concurrency-safe RaisedAmount

If two requests both read 100 and each adds 10, both write 110 and one donation is lost. `CampaignRepository.IncreaseRaisedAmountAsync` lets the database do the addition instead:

```sql
UPDATE Campaigns SET RaisedAmount = RaisedAmount + @amount WHERE Id = @id
```

The row stays locked until commit, so simultaneous donations to one campaign are applied one after the other. The campaign is loaded after the update, so the goal check uses the new total.

| | Atomic `ExecuteUpdateAsync` (chosen) | RowVersion with retry |
| --- | --- | --- |
| Lost updates | Never, with no retry | Prevented, but needs a retry loop |
| Popular campaign | One fast statement | Conflicts and retries slow it down |
| Domain rules | Bypasses the entity, so a reload is needed | Every rule runs through the entity |
| Best for | Simple counters | Any kind of change |

**Trade-off accepted:** the update skips `Campaign.ApplySuccessfulDonation()`, so the handler does the related checks. RowVersion is still used for edits, where conflicts are rare and domain logic matters more.

### Unique receipt numbers

The format is `DN-{year}-{6-digit sequence}`, for example `DN-2026-000042`. The number comes from the SQL Server sequence `dbo.ReceiptNumbers`:

- **Atomic.** Concurrent requests always get different values, even from several API instances.
- **No waiting.** The value is not tied to the transaction, so one request does not wait for another to commit.
- **Second line of defense.** A unique index on `Donations.ReceiptNumber`, filtered on `IS NOT NULL`, rejects any duplicate.

**Trade-off accepted:** gaps are possible, because a value is not returned when a transaction fails. The sequence also does not restart each year.

| Rejected alternative | Problem |
| --- | --- |
| `MAX(ReceiptNumber) + 1` | Two requests can read the same maximum. |
| Counter table in the transaction | No gaps, but every success flow waits on one locked row. |
| In-memory counter | Not shared between instances, and lost on restart. |

### Caching and invalidation

**Pattern.** Cache-aside behind `ICacheService`. Handlers never see `IDistributedCache`, so the storage can change without touching them. Redis replaced the in-memory cache because each API instance has its own memory, so an eviction in one would not reach the others.

**What is cached**

| Data | Key | Group |
| --- | --- | --- |
| Public and admin campaign lists | `campaigns:list:{lang}:page=…:size=…:cat=…:search=…:sort=…:desc=…` | `campaign-lists` |
| Categories list | `categories:list:{lang}` | `categories` |
| Campaign details | `campaigns:details:{lang}:{id}` | None |

The language is part of each public key, otherwise an Arabic user could receive English data. Admin lists have both languages, so their keys have none. User-specific data, such as `/donations/mine`, is never cached.

**Evicting lists.** One change can affect many pages, and `IDistributedCache` cannot delete by prefix. So each group stores a version id that is part of every key: `campaign-lists:v=170df3…:campaigns:list:ar:page=1:…`. Writing a new version makes every key in the group miss at once.

**Evicting details.** Details are removed by exact key for `en` and `ar`, so other campaigns stay cached.

| Event | Evicts |
| --- | --- |
| Campaign created | `campaign-lists` |
| Campaign updated or deleted | `campaign-lists` and its details |
| Donation succeeded | `campaign-lists` and its details |
| Category created, updated or deleted | `categories` |
| Category renamed | Also `campaign-lists` and the details of its campaigns |

**Timing.** Handlers only record evictions in `ICacheEvictions`. They run after the commit, and a failed command evicts nothing.

**Expiration.** Entries expire after 15 minutes, or after 120 seconds without use. This covers changes that have no event, such as a campaign passing its `EndDate` while in a cached list. Details always recheck `EndDate` and recalculate `daysLeft`.

**When Redis is down.** `CacheService` logs a warning and reads from the database. A cache should make the API faster, not decide whether it works. If an eviction fails, old data can remain until it expires.

### Localization

`en` (default) and `ar` are supported. `UseRequestLocalization` picks one from `Accept-Language`, and a missing or unsupported value becomes `en`. It is the first middleware, so error responses are localized too.

- **Stored data** (title, name, description) has `Ar` and `En` columns and is never translated. Public endpoints return one language. Admin and manager endpoints return both.
- **Messages** (errors, validation, success) are in `src/DonationHub.Application/Resources`, in `SharedResource.resx` and `SharedResource.ar.resx`.

Errors and domain exceptions carry a code. It is translated only when the response is built, so the Domain does not depend on localization. The response fields, title search and cache keys all use the same `RequestLanguage` value.

**To add an error,** add its code as a key in both `.resx` files. `SharedResourceTests` fails if one is missing.

### API versioning

The version is in the URL (`/api/v1/...`), so it is visible in logs and easy to test. Each version has its own OpenAPI document.

### Rate limiting

| Policy | Applies to | Counted per | Default per minute |
| --- | --- | --- | --- |
| Global | Every endpoint | IP | 100 |
| `auth` | Login, register, refresh | IP | 10 (sliding window) |
| `donations` | Creating a donation | User | 20 |

`auth` counts by IP because the caller is not logged in yet. `donations` counts by user because many users can share one IP. `UseRateLimiter` therefore runs after `UseAuthentication`, otherwise the user id would be unknown.

A rejected request returns `429 Common.RateLimited` with a `Retry-After` header in seconds. The sliding window limiter does not report a wait time, so `auth` always sends the full window, 60.

### CORS

One named policy applies to every endpoint, with origins from `Cors:AllowedOrigins`.

- **An empty or invalid list stops the application.** The default is `http://localhost:3000`. Origins are exact (`scheme://host[:port]`), with no wildcard, path or trailing slash.
- **When deploying, override every index.** Arrays merge by index, so `Cors__AllowedOrigins__0` replaces only the first entry.
- **Methods and headers are explicit.** Methods: `GET`, `POST`, `PUT`, `DELETE`. Request headers: `Authorization`, `Content-Type`, `Accept-Language`. Exposed response headers: `Retry-After`, `Location`.
- **No `AllowCredentials()`.** Tokens are sent in the `Authorization` header, not in cookies.
- **`UseCors` runs before authentication and rate limiting.** A preflight request has no token, and the browser can only read a `401` or `429` that has CORS headers.

CORS is not server security. Only browsers enforce it. Postman and curl ignore it.

### CancellationToken

Controllers pass the request's token through MediatR to handlers, repositories and EF Core. When a client disconnects, the running query can stop instead of wasting database time.

## Error responses

Successful responses use an envelope: `{ data, success, statusCode, errors, message, timeStamp }`.

Every error is **RFC 9457 ProblemDetails** (`application/problem+json`) with a `traceId`. Errors raised by the application also have a `title` in the request language and a `code` that never changes with the language, so clients should check `code`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Campaign not found.",
  "status": 404,
  "traceId": "0HNR5VJGOHCR8:00000001",
  "code": "Campaign.NotFound"
}
```

Validation failures also have `errors`, grouped by field:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "Validation.Failed",
  "errors": {
    "Email": ["Invalid email format."]
  }
}
```

Handlers return Results and know nothing about HTTP. `ProblemDetailsResultFilter` converts a failed Result, so controllers need no error code. `UseStatusCodePages` covers requests rejected before a controller runs, such as a missing token.

An unknown URL (`404`) or an unsupported method (`405`) matches no endpoint, so the response has a `traceId` but no `code`, and its title is always in English.

| Error type | Status | Example |
| --- | --- | --- |
| Validation | 400 | `Validation.Failed` |
| Unauthorized | 401 | `Auth.Unauthorized` (no valid token), `Auth.InvalidCredentials`, `Auth.RefreshTokenInvalid` |
| Forbidden | 403 | `Auth.Forbidden` (wrong role), `Auth.AccountDeactivated` |
| NotFound | 404 | `Campaign.NotFound`, `Donation.NotFound` |
| Conflict | 409 | `Campaign.NotActive`, `Campaign.ConcurrencyConflict`, `Category.HasCampaigns`, `Donation.InvalidState` |
| UnprocessableEntity | 422 | `Campaign.GoalBelowRaised`, `Campaign.EndDateInPast`, `Donation.AmountOutOfRange` |
| TooManyRequests | 429 | `Common.RateLimited` |
| Unexpected | 500 | `Common.Unexpected` |

**Unexpected errors.** `GlobalExceptionHandler` logs the full exception with its `traceId`. The client gets only a general message, because an exception text can contain internal details. To investigate a `500`, search the log for its `traceId`. Development behaves the same way, so the stack trace is in the console, not in the response.

## Testing

```bash
dotnet test
```

The tests do not need SQL Server or Redis. They follow Arrange–Act–Assert and cover domain rules, validators, handlers, pipeline behaviors, cache keys and eviction, and localization. Repositories are mocked and time is controlled, so results are repeatable.

## Packages

| Package | Purpose |
| --- | --- |
| MediatR | CQRS and pipeline behaviors |
| FluentValidation | Request validation |
| EF Core SQL Server, ASP.NET Core Identity | Persistence and users |
| Microsoft.Extensions.Caching.StackExchangeRedis | Distributed cache |
| Asp.Versioning.Mvc | API versioning |
| Scalar.AspNetCore | API documentation |
| xUnit, Moq 4.18.4, FluentAssertions 7.0.0 | Testing |

Do not upgrade MediatR, Moq or FluentAssertions without a mentor's approval. The program fixes their versions for licensing reasons: FluentAssertions 8+ and MediatR 13+ are commercial.

## What each sprint added

| Sprint | Added |
| --- | --- |
| 1 | Clean Architecture, domain model, EF Core and migrations, soft delete, options validation, Identity with JWT and refresh-token rotation, categories, Scalar |
| 2 | CQRS with MediatR, Result pattern, validation pipeline, global exception handling, campaigns with optimistic concurrency, `TimeProvider`, unit tests |
| 3 | Resource-based authorization, donations with an atomic success flow, paging and filtering, Redis caching, localization, API versioning, rate limiting, CORS |

## Known limitations

- **MediatR version.** The project references 14.2.0. The program requires `[12.5.0]`.
- **Simultaneous campaign edits.** An outdated `rowVersion` returns `409`. If two saves collide at the same instant, `DbUpdateConcurrencyException` is not caught and the response is `500`.
- **Soft-deleted campaigns.** Their donations are hidden from the list endpoints, but `GET /donations/{id}` still returns them.
- **Docker** is used only for Redis. The API's `Dockerfile` does not build yet. Full Docker support is planned for Sprint 6.
