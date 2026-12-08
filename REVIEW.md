# Review rules: KedrStore

Checklist for `/code-review` on every pull request. It lists what to check; the full rules and reasons are in [AGENTS.md](AGENTS.md). Report only real violations in the changed code, with the file and line.

## Architecture

- A module uses another module only through its `Contracts` project; no reference to another module's `Domain`, `Application` or `Infrastructure`.
- `Domain` has no EF Core, ASP.NET Core or transport DTOs; `Application` does not reference `Infrastructure`; the API layer holds only binding, authorization and result mapping.
- Hosts hold composition only; no business rules in `Host.*`.
- No cross-schema foreign keys; every module owns its schema.
- Folders follow features and aggregates. Flag any `Common`, `Shared`, `Helpers`, `Utils`, `Misc`, `Manager` or kind-of-class folder (`Handlers/`, `Services/`).
- A folder holds at most six code files (`src/` and `tests/`); a seventh must split into named subfolders of at least two files. No empty, wrapper or one-file folders. Only EF `Migrations/` are exempt.
- One use case is one folder with its command or query, handler and validator. Commands change state, queries do not.

## Domain

- Aggregate roots are marked, only roots are changed from outside, and their parts change through the root; rules are checked in the root.
- Entity ids are typed value objects, not a bare scalar in the Domain; value objects are `readonly record struct`.
- Entities are created through `Create` factories that return `Result`; no public setters.

## Errors and validation

- A broken business rule returns `Result` with a typed `Error`; no `throw` for business rules in `Domain` or `Application`.
- Every input has a FluentValidation validator with Ukrainian messages.
- A unique-index violation is caught and returned as a conflict, never a 500.

## Data

- Reads use `AsNoTracking` or a projection and filter, sort and page in SQL; never load whole entities for a list.
- No query and no `SaveChanges` inside a loop (no N+1); one `SaveChanges` per command; repositories never save on their own.
- Search splits input into words, each an escaped `ILIKE` on a `gin_trgm_ops`-indexed column.
- Shared mutable state has a named race guard (conditional `UPDATE`, row version or lock).
- A migration is backward compatible with the previous release.
- Caches hold read records only, never domain entities.

## Async

- `CancellationToken` flows from the endpoint through the whole call chain.
- No `.Result`, `.Wait()` or `.GetAwaiter().GetResult()` on tasks; no `async void`.

## Endpoints and side effects

- Every endpoint has `WithName` (unique camelCase), `WithSummary`, `Produces<T>` per body and `ProducesProblem`; `docs/sdd/contracts/openapi.json` is regenerated and committed, never hand-edited.
- Every endpoint has a written rate limit decision; anonymous, upload, export, credential and message-sending endpoints use `RequireRateLimiting`.
- Creates of money, stock, orders, numbered documents, public form submissions and outgoing messages take an idempotency key saved under a unique index; a repeat returns the first result.
- Side effects outside the transaction go through the outbox; outbox, scheduler and webhook handlers are safe to run twice.
- A new admin page, endpoint or action is wired into the access rights (policy and access catalog).

## Process

- A change that adds or renames a module, host, endpoint folder or feature updates the system map, module map and feature map in the same PR.
- A new lasting decision (module, external system, deploy way) has an ADR and a C4 update.
- No secrets in code or config files.

- Kedr sells door hardware only (wholesale and retail); flag service features (fitting, repair).
