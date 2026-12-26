# Module rules

When to create a business module, how it is built, how modules talk to each other, how folders are organized inside it and in tests, where its data lives, and how its input is validated. The same text is used in BreviERP and in the shared backend documentation template. General layer rules are in the [backend rules](backend-rules.md).

## Owning module first

Every feature belongs to one business module. Before an SDD design, name the owning module from the [module map](../architecture/overview/modules.md) and the data it owns.

- If the feature changes data or rules that an existing module owns, it goes into that module, even when it is large.
- If the feature introduces a new business capability whose data no existing module owns and whose rules do not depend on another module's internals (for example articles and static site pages next to a catalog), propose a new module in the SDD instead of growing an unrelated one. Example: content pages belong in a `Content` module, not in `Catalog`.
- A new module is an architecture decision: record it in the SDD design with the owned data, the public contract other modules may use, and the alternatives considered (extend an existing module or create a new one). The user accepts it before implementation.
- Do not split a capability into a separate module only because it has many files; size is a reason to split folders inside the module.

## Solution root

```text
KedrStore.sln
├── Directory.Build.props      settings shared by every project: TargetFramework, Nullable, ImplicitUsings, analyzers
├── Directory.Packages.props   central package management: every NuGet version, ManagePackageVersionsCentrally=true
├── global.json                SDK version
├── src/                       Bootstrapper/ (hosts), BuildingBlocks/ (shared code), Modules/<Module>/ (business modules)
├── tests/                     UnitTests/, IntegrationTests/, ArchitectureTests/
├── tools/                     scripts the team runs by hand
└── docs/
```

- A `.csproj` holds only what is specific to that project: its SDK, references, and `<PackageReference Include="..." />` without `Version`. Settings that every project shares go into `Directory.Build.props`; package versions go only into `Directory.Packages.props`, so one package has one version in the whole solution.
- Dockerfiles that restore before copying the sources copy `Directory.Build.props`, `Directory.Packages.props`, and `global.json` together with the project files.
- No other files at the root besides the solution, these props files, repository configuration (`.editorconfig`, `.gitignore`, `.gitattributes`, `.config/`), `README.md`, `AGENTS.md`, `CLAUDE.md`, and the license.

## Module shape

Every business module has the same five projects, plus an optional sixth, `<Module>.Mcp`, when the module offers tools to AI clients ([AI adapters](#ai-adapters-inbound-and-outbound)). The host only registers modules; it holds no business code.

| Project | Owns | References |
| --- | --- | --- |
| `<Module>.Domain` | Aggregates, entities, value objects, domain errors and events, invariants | `BuildingBlocks.Domain` only |
| `<Module>.Application` | Commands, queries, handlers, FluentValidation validators, ports for persistence and integrations | `<Module>.Domain`, `<Module>.Contracts`, `BuildingBlocks.Application`, other modules' `Contracts` only |
| `<Module>.Infrastructure` | `DbContext`, entity configurations, migrations, repositories, external clients, implementations of the module's own `Contracts` | `<Module>.Application`, `<Module>.Domain`, `BuildingBlocks.Infrastructure`, other modules' `Contracts` only |
| `<Module>.Api` | Thin Minimal API endpoints that map the HTTP request to one Mediator command or query and the result to HTTP; the `Add<Module>Module()` registration and `Map<Module>Endpoints()` | `<Module>.Application`, `<Module>.Infrastructure` (registration only), `BuildingBlocks.Api`, other modules' `Contracts` only (for example access policy names) |
| `<Module>.Contracts` | What other modules may use: read and command interfaces, their DTOs, integration events, shared constants | no project of this or another module; only base packages such as `Ardalis.Result` |
| `<Module>.Mcp` (optional) | MCP tools for AI clients: thin adapters that map tool arguments to one Mediator command or query and the result to a tool result; `Add<Module>Mcp()` | `<Module>.Application`, `<Module>.Contracts`, other modules' `Contracts` only, `BuildingBlocks.Api`, the MCP SDK |
| Host | `Program.cs`, configuration, middleware, the list of modules | each module's `Api` (and `Infrastructure` for job or seed hosts) |

- Scaffold projects with the .NET CLI (`dotnet new classlib`, `dotnet sln add`, `dotnet add reference`) and match the existing modules' folder layout and project settings instead of writing project files by hand.
- Create `<Module>.Contracts` together with the module, even while it is empty: it is the only place another module may look at.
- Register the module in the host with one call, `Add<Module>Module(configuration)`, defined in `<Module>.Api/DependencyInjection/`. It registers the module's Application, Infrastructure, and Contracts implementations, and its MCP tools when it has an `Mcp` project; `Map<Module>Endpoints()` maps its endpoint groups. Endpoints and request models never use Infrastructure types.
- **Ports and DI, one chain.** Application declares what it needs as interfaces in `Application/Abstractions/` (`IOrderRepository`, `IUnitOfWork`, `IOneCClient`; for time use .NET `TimeProvider`). Infrastructure implements them (`Persistence/` for the `DbContext` and repositories, `Integrations/<System>/` for a client and its options) and binds them in one public entry point, `Add<Module>Infrastructure(configuration)`, in `Infrastructure/DependencyInjection/`. `Add<Module>Module(configuration)` in the Api calls it plus the Application registration (validators). The host's `Program.cs` calls only `Add<Module>Module(...)` for each module. Smaller public `Add*` helpers exist only when a job host or a test needs a subset, and say so in their summary.
- **Lifetimes.** A Singleton (and any `BackgroundService` or `IHostedService`, which are Singletons) never takes a Scoped service such as a `DbContext`, a repository, or the current user in its constructor; it takes `IServiceScopeFactory` and creates a scope per operation (`using var scope = scopeFactory.CreateScope();`). Both hosts turn on `ValidateScopes` and `ValidateOnBuild` in every environment, so a captive dependency or a missing registration fails at startup; `ServiceProviderValidationTests` builds both containers in Production mode.
- Add the module to the architecture tests so its project references, its isolation, and its folder rules are checked.

## Shared building blocks

Code that every module uses lives in `src/BuildingBlocks/` (some solutions call these projects `Shared.*`; the name does not matter, the content rules do). Each shared project mirrors one layer and follows that layer's dependency rules.

```text
src/BuildingBlocks/
├── BuildingBlocks.Domain           kernel: Entity, AggregateRoot, Result/Error, Money, strongly typed ids, Guard
├── BuildingBlocks.Application      Mediator pipeline behaviors, ports (ICurrentUser, IClock, ICacheService, INotificationSender), paging, text and phone normalization
├── BuildingBlocks.Infrastructure   EF base DbContext and interceptors, outbox, logging, caching, notification and other client implementations, migration and seed runners
└── BuildingBlocks.Api              Result→HTTP mapping, problem details, exception and correlation middleware, endpoint conventions
```

- `BuildingBlocks.Domain` (the kernel) holds only primitives that have no business meaning of their own: base entity and event types, `Result`/`Error`, `Money`, ids, guards. No EF Core, no ASP.NET Core or HTTP, no logging, no configuration, no business rule of any module. Allowed packages: value-object and result libraries (for example `Vogen`, `Ardalis.Result`, `Ardalis.SmartEnum`, a money type).
- `BuildingBlocks.Application` holds use-case plumbing and ports: pipeline behaviors and the interfaces that Infrastructure implements. It references no EF Core, database driver, ASP.NET Core Identity, HTTP client, bot, file-format, or scheduler package; their implementations go to `BuildingBlocks.Infrastructure` (or a module's Infrastructure) behind a port.
- `BuildingBlocks.Infrastructure` holds the technical implementations every module shares: base persistence, the outbox when the project has one, logging and telemetry setup, cache, notification clients, middleware that is not HTTP-specific. It references `BuildingBlocks.Application` and `BuildingBlocks.Domain`, never a module.
- `BuildingBlocks.Api` holds HTTP-only helpers and middleware. It references `BuildingBlocks.Application`, never a module.
- An integration with one external system that several modules use is its own project, `BuildingBlocks.Integrations.<System>`, with the Infrastructure rules.
- No business logic in building blocks: a rule that belongs to one module (pricing, order status, catalogue codes) stays in that module, even when two modules need it; the other module reads it through `Contracts`.
- Folders inside a shared project follow the same rules as a module: by concern (`Persistence/`, `Outbox/`, `Logging/`, `Notifications/`, `Behaviors/`, `Results/`), never `Helpers/`, `Utils/`, `Extensions/`, `Services/`, `Common/`, `Contracts/`, or a misspelled name. Registration extensions go to `DependencyInjection/`.
- The architecture tests check the package and project references of each building-block project and that no building-block project references a module.

## Transactional outbox

A use case that writes data and also has an external side effect (1C or another ERP, Telegram or e-mail, site revalidation, payment or delivery API, CDN upload) or must tell another module about the change does not call the outside world inside or around its transaction. It writes an outbox row in the same `SaveChanges`; after the commit the request tries the row once, and a dispatcher retries what is left.

- The outbox table and the dispatcher are shared code in `BuildingBlocks.Infrastructure`; each module owns its rows (in its own schema) and its handlers. Handlers are idempotent: the receiver gets a stable key and ignores a repeat ([idempotency rules](idempotency-rules.md) section 3).
- On a scale-to-zero host such as Cloud Run there is no in-process loop, hosted timer, or Hangfire. One protected internal endpoint per backend (`POST /internal/outbox/dispatch`, OIDC token of the scheduler's service account) is called every minute by one Cloud Scheduler job; it returns at once when nothing is due. No message bus or MassTransit.
- A failed row stays visible (admin page or log alert) with its last error after the retry limit; nothing is dropped silently.
- Not for work inside one module's transaction, for read-only calls, or when the user must see the external result synchronously.
- The SDD design names the message types, payload, handler, idempotency key, and retry limit. Details: the `backend-feature-spec` skill reference `references/transactional-outbox.md`.

**KedrStore today:** the shared outbox is in `BuildingBlocks` ([platform spec 006](../specs/platform/006-transactional-outbox/README.md)); Sales has its table `sales."OutboxMessages"`; the site quick order, manager orders to 1C with their Telegram alert, and the Identity deletion of removed customers go through it, and the scheduler tick dispatches it every five minutes. No module keeps its own queue table or job any more.

## AI adapters: inbound and outbound

An AI feature reaches a module from two sides, and each side has a fixed place ([ADR-0019](../architecture/decisions/0019-ai-adapters-mcp-project-and-model-clients.md)). The direction decides the layer, as for any adapter.

| Direction | Who calls whom | Where it lives | Example |
| --- | --- | --- | --- |
| Inbound | An AI client (Claude, ChatGPT, an IDE, another agent) calls the application through the Model Context Protocol (MCP) | `<Module>.Mcp`, the module's optional sixth project | a tool `get_order_status` that sends `GetOrderStatusQuery` |
| Outbound | The application calls a model | the client (`IChatClient`, a provider SDK) in `<Module>.Infrastructure/Integrations/<Provider>/`, behind a port in `<Module>.Application/Abstractions/` | reading a supplier invoice, an order draft from free text |

- **An MCP server is an inbound adapter, not infrastructure.** It does for AI clients what an endpoint does for HTTP. A module that offers tools gets `<Module>.Mcp`; a module without tools has no such project.
- **References.** `<Module>.Mcp` references only its own `Application` and `Contracts`, other modules' `Contracts` (for example `Identity.Contracts` for the current user and policy names), `BuildingBlocks.Api` and the MCP SDK (`ModelContextProtocol.AspNetCore`). Never its own `Domain` or `Infrastructure`, another module's `Mcp`, or a host. Only the module's own `Api` references `<Module>.Mcp`, to register it.
- **A tool is a thin adapter:** arguments → one command or query → `ISender` → tool result through the shared `Result` mapping. No business rule, validation, query, or `try`/`catch` in it; FluentValidation and the rules run in the use case exactly as for an endpoint. Tool classes are grouped by feature (`Tools/<Feature>/<Feature>Tools.cs`) under the folder axiom. Every tool has a `Description` written for the model and a `snake_case` name; a read tool is marked read-only; a write tool makes a draft or a reversible change that a person confirms; a delete tool needs its own decision in the feature spec.
- **Registration.** `Add<Module>Mcp()` in `<Module>.Mcp` registers its tool classes, and `Add<Module>Module()` calls it. The host maps one endpoint, `/mcp`, through the shared setup in `BuildingBlocks.Api/Mcp/` (Streamable HTTP, stateless, a call filter that logs every call, `Result` to tool result, the MCP rate limit policy, the authorization policy) and keeps no list of tools: removing a module, or its `Mcp` reference, removes its tools.
- **Who is calling.** Tools run with the signed-in user's permissions, never a service account; the user or company never comes as an argument from the model. A remote server for claude.ai, Claude Desktop, the Claude mobile app or ChatGPT connectors needs OAuth 2.1, so the application's own identity module is the authorization server: protected resource metadata (RFC 9728) and authorization server metadata, dynamic client registration (RFC 7591) with redirect hosts on an allowlist, authorization code with PKCE `S256` only, public clients only, and a one-time code that is short-lived, hashed and bound to the client, redirect URI, PKCE challenge and user. The access token is an ordinary session of that user: the same lifetime, permissions and revocation as a browser sign-in. The OAuth endpoints are anonymous by design, use the sign-in rate limit policy, and are listed in the anonymous-endpoint tests. An outside identity provider needs its own ADR.
- **Outbound: a port, then a client.** Application declares the port with the module's own types; the client and its options live in `Integrations/<Provider>/` of the module's Infrastructure, or in `BuildingBlocks.Integrations.<Provider>` when several modules use one provider. When the provider needs data of its own (settings, prompts, monthly usage and a budget), it is a module whose `Contracts` expose the port. Tools that the application gives a model (`AIFunction`) wrap the module's use cases the same way MCP tools do: one command or query each, no rule of their own.
- **SDK boundary.** Only `*.Mcp` projects and `BuildingBlocks.Api` reference the MCP SDK; only Infrastructure and `BuildingBlocks.Integrations.*` projects reference model packages (`Microsoft.Extensions.AI*`, `Microsoft.Agents.AI*`, `Microsoft.SemanticKernel*`, `OpenAI`, `Azure.AI.OpenAI`, `Anthropic*`, `Google.GenAI`).
- **Checked by** `tests/ArchitectureTests/Modules/AiAdapters/` (the references and SDK boundaries above). The first module with tools adds, in the same change, tests that every tool has a description and a `snake_case` name and that no tool deletes without a recorded decision, the MCP rate limit policy to the rate limit coverage test, and the OAuth endpoints to the anonymous-endpoint list. The AI design of the feature (pattern, evals, prompt injection) follows the `ai-integration` plugin skills.

**KedrStore today:** no module has tools or calls a model yet. The SEO MCP server for categories and products and the AI order draft are planned; each lands in this shape.

## Communication between modules

A module never reads another module's database, entities, `DbContext`, repositories, handlers, or Domain types. It uses only the other module's `Contracts` project.

- **Provider.** The module that owns the data publishes what others need in `<Module>.Contracts`: a small interface such as `IProductPriceReader`, the DTOs it returns (plain records, not Domain types), and integration events. The provider implements the interface in its Infrastructure (or Application) and registers it in `Add<Module>Module()`.
- **Consumer.** The module that needs the data references the provider's `Contracts` project from its Application (or Infrastructure, for an adapter) and injects the interface. Its unit tests replace the interface with a fake.
- **Reads** go through a contract interface. **"After X happens"** reactions go through an integration event declared in the provider's `Contracts` and handled in the consumer's Application, so the provider does not know the consumer.
- **Commands** to another module, such as "create a production order", are also a contract interface or an event; never call another module's handler or Mediator request type directly.
- Keep each contract small and named in the provider's words. Change it compatibly: add members or new interfaces instead of changing a shape a consumer already uses.
- The host does not implement cross-module adapters. An adapter that maps a provider's contract into the consumer's own port lives in the consumer's Infrastructure under `Adapters/<Provider>/`.

## Folder structure inside a module

Folders follow the business, not the kind of class. The same applies to the whole repository: no dump folders such as `Common/`, `Misc/`, `Helpers/`, `Utils/`, `Temp/`, or `Old/`, and no stray scripts or files at a project root. Do not create layer-wide type folders such as `Entities/`, `Interfaces/`, `DTOs/`, `Models/`, `Services/`, or `Configurations/` that collect unrelated features; the only type folders are `ValueObjects/`, `Enums/`, and `Errors/` inside one large Domain aggregate (see below). Namespaces follow folders.

### The folder axiom: at most six files

**A folder holds at most 6 code files. When it would hold more, split it by meaning into named subfolders of at least two files each. No empty folders, no wrapper folders (a folder with no files and a single subfolder), and no new one-file folders. Only generated code (EF `Migrations/`, `Generated/`) is exempt.**

- It applies to every backend project: modules, `BuildingBlocks`, hosts, and every test project.
- Split by sub-concept (`Orders/Sync/`, `Attributes/Aliases/`, `Outbox/Dispatch/`), never by type, except the Domain aggregate split below.
- A file that only one use case uses moves into that use case's folder instead of staying in `Shared/`; two tiny records of one use case go into the file of the type that holds them (`OrderDetailDto.cs` holds its line and counterparty records).
- The levels of the layout are not wrappers even with one child: `Commands/`, `Queries/`, `Jobs/`, `Adapters/<Provider>/`, and `Integrations/<System>/`.
- Existing one-file folders named by an aggregate or feature (`Persistence/Slugs/`) may stay; a split never creates a new one.
- The architecture test `CodeFolders_HoldAtMostSixFiles_AndAreNeitherEmptyNorWrappers` fails on a folder with more than six `.cs` files, an empty folder, or a wrapper, in `src/` and `tests/`. Every feature audit and every general audit runs it and lists each violation.

```text
<Module>.Domain/
  <Aggregate>/                     Order.cs, OrderLine.cs, OrderStatus.cs, OrderId.cs, OrderErrors.cs, OrderPlaced.cs
  <Aggregate>/<Part>/              when the aggregate grows: a sub-concept such as Aliases/ or Members/
  <Aggregate>/ValueObjects|Enums|Errors/  when the aggregate still has more than six files: the entity stays on top
<Module>.Application/
  Abstractions/                    ports: what Application asks from the outside world (IOrderRepository, IUnitOfWork, IClock, ICatalogDbContext)
  Features/<Feature>/
    Commands/<UseCase>/            PlaceOrderCommand.cs, PlaceOrderHandler.cs, PlaceOrderValidator.cs, PlaceOrderResponse.cs
    Queries/<UseCase>/             GetOrderDetailsQuery.cs, GetOrderDetailsHandler.cs, GetOrderDetailsValidator.cs, OrderDetailsDto.cs
    EventHandlers/                 handlers of domain or other modules' integration events for this feature
    Shared/                        DTOs, mapping, and policies used by several use cases of this feature;
                                   past six files, named groups such as Shared/Reading/, Shared/Writing/
<Module>.Infrastructure/
  Persistence/                     <Module>DbContext.cs, design-time factory, Migrations/
  Persistence/<Aggregate>/         entity configurations, repository, read queries of that aggregate
  Persistence/Seed/                the module's seed data and its embedded files, in one folder
  Integrations/<System>/           external clients such as 1C, Telegram, storage
  Adapters/<Provider>/             adapters from another module's Contracts to this module's own ports
  Contracts/<Feature>/             implementations of the module's own Contracts interfaces
  DependencyInjection/             registration of the layer
<Module>.Api/
  Endpoints/<Feature>/             <Feature>Endpoints.cs only (one MapGroup per audience)
  Endpoints/<Feature>/<UseCase>/   <UseCase>Endpoint.cs with its own request and response records
  Endpoints/<Feature>/Shared/      response records or mapping used by two or more endpoints of the feature
  DependencyInjection/             Add<Module>Module()
<Module>.Contracts/
  <Feature>/                       interfaces, DTOs, integration events, constants other modules use
```

- **Domain.** One folder per aggregate holds its root, child entities, value objects, enums, errors, and events. A value object used by several aggregates gets a folder named after the concept (`Money/`, `Slugs/`). A small aggregate stays flat. When an aggregate has more than six files, first split out a sub-concept with its own entity (`Aliases/`); if it still has more than six, move its value objects to `ValueObjects/`, enums to `Enums/`, and errors to `Errors/`, keeping the root entity and child entities on top.
- **Application, one use case = one folder.** Every use case is one folder under `Commands/` (changes state) or `Queries/` (reads only), named after the action (`PlaceOrder`, `GetOrderDetails`). The folder holds, flat and together, everything of that use case: the request (`<UseCase>Command` or `<UseCase>Query`), its handler (`<UseCase>Handler`), its validator (`<UseCase>Validator`), and its result (`<UseCase>Response` for a command, `<Name>Dto` for a query). One request per folder: a second query or command is a second folder. No subfolders inside a use case (`DTOs/`, `Validators/`, `Models/`); a type that two use cases share goes to the feature's `Shared/`. Ports that Application needs from the outside world (repositories, unit of work, clock, read `DbContext` interfaces, external services) live in `Abstractions/` and are implemented in Infrastructure. A command handler never returns a read model bigger than the new identifier or status; a query handler never changes state. Admin, public, and mobile variants of the same feature live in the same feature folder as separate use cases (`GetRedirects`, `GetPublicRedirects`), not in separate `Public…` feature folders. A use case's request and response types live in its folder; the name `Contracts` is reserved for the module's Contracts project.
- **Infrastructure.** Persistence is grouped by aggregate, the same names as in Domain, with the `DbContext` at the `Persistence/` root and seed data in one `Persistence/Seed/`; integrations by external system (`Integrations/OneC/`, `Integrations/Telegram/`); a sync job's entry point and steps are Application code (`Features/OneCSync/Jobs/`) behind ports.
- **Api (Minimal API).** Endpoints are grouped by the same features as Application, never in one flat `Endpoints/` folder. `Endpoints/<Feature>/<Feature>Endpoints.cs` maps the feature's groups (admin, public, mobile) with their route prefix, authorization policy, and tags; each use case has its own folder `Endpoints/<Feature>/<UseCase>/` with `<UseCase>Endpoint.cs` and its HTTP `Request` and response types; what two or more endpoints of the feature use goes to `Endpoints/<Feature>/Shared/`. The feature folder itself holds only the route group file, so it reads as a table of contents, never as a pile of files. The endpoint maps the `Request` to the Application command or query; the HTTP request is never bound straight to a command or query, so the API contract and the use case can change separately. Every endpoint names itself with `WithName` (camelCase operation id) and `WithSummary`, declares `Produces<T>`/`ProducesProblem`, and the build writes the OpenAPI document from these ([ADR-0013](../architecture/decisions/0013-openapi-generated-from-code.md)).
- The folder axiom above applies to every layer: more than six files means a split by meaning.

## Layer responsibilities and the handler

| Where | Does | Example |
| --- | --- | --- |
| Handler (Application) | the order of steps | load, call the domain, save |
| Aggregate (Domain) | the rules | no zero quantity, minimum order sum 500, a shipped order cannot be cancelled |
| Infrastructure | how exactly data is stored and fetched | EF Core, the 1C HTTP client |
| Api | HTTP | route, request model, status codes |

A command handler follows five steps:

1. Load the data it needs (aggregates through the module's ports, read models through `Contracts` of other modules).
2. Check what needs outside data: the referenced product exists, a slug is free, a configured root category is excluded. Return `NotFound` / `Invalid` / `Conflict` here.
3. Call the aggregate's method; the business rules are checked there and raise a domain error. The handler does not repeat or replace them (no `if (order.Status == Shipped) return Conflict` next to `order.Cancel()`); the pipeline maps a domain error to the response.
4. Save everything with one `SaveChanges`, that is one transaction. A batch command that processes items independently (an import, a migration of old files) may save once per item and says so in its summary.
5. Return a simple result: the new id, a status, or a DTO from the use-case folder, never a domain entity or value object.

- **Rich domain.** Entities have private setters and change state only through methods that check their invariants; a rule that involves only one aggregate's own data lives in that aggregate, not in the handler. A rule that needs several aggregates of the same module goes to a domain service in `Domain/<Aggregate>/`, called by the handler.
- **Queries** read through projections straight to DTOs (`Select`), never load aggregates to map them, and never call `SaveChanges`.
- **Api** endpoints map the HTTP request to one Mediator command or query and the result to HTTP through the one error mapper; they hold no rule, no query, no `try`/`catch`, and no domain type. One endpoint never sends two messages: if the second fails, the first is already saved. Steps that belong together are one command that saves once; work that may happen later goes through the outbox.
- The architecture tests check that request result types and Api code use no Domain types and that Domain entities have no public setters.

## Test structure

Tests mirror the code they check, so a test is found the same way as its code.

```text
tests/UnitTests/<Module>/Domain/<Aggregate>/                <Aggregate>Tests.cs
tests/UnitTests/<Module>/Application/<Feature>/             <UseCase>HandlerTests.cs, <UseCase>ValidatorTests.cs
tests/IntegrationTests/<Module>/Api/<Feature>/              HTTP tests of the feature's endpoints
tests/IntegrationTests/<Module>/Persistence/<Aggregate>/    database tests of that aggregate
tests/IntegrationTests/<Module>/Integrations/<System>/      external system adapters
tests/IntegrationTests/<Module>/Contracts/<Feature>/        the module's Contracts implementations
tests/IntegrationTests/Platform/                            host, pipeline, jobs
tests/ArchitectureTests/<Rule>/                             one folder per rule group: Layers, Modules, Folders, Hosts
tests/<Kind>/TestSupport/                                   factories, fakes, builders shared by that test project
```

- A test file sits in exactly one module and one layer folder; a namespace follows its path. No loose files at a test project root and no folders such as `Misc/`, `Helpers/`, `Common/`, or `Temp/`.
- The folder axiom holds in tests too: a module folder with more than six test files splits by feature (`IntegrationTests/Content/Articles/`, `IntegrationTests/Sales/OneC/OrderDelivery/`).
- Every module has at least: unit tests of its Domain aggregates, unit tests of its command and query handlers and validators, integration tests of its endpoints and persistence, and its place in the architecture tests.

## Architecture tests

The rules above are only real when a test fails on a violation. The architecture test project (`tests/ArchitectureTests/`) checks, for every business module:

- `Layers/`: Domain references only `BuildingBlocks.Domain` and throws only programming-error exceptions; Domain properties have no public setter; Application references no Api, Infrastructure or host; Api references only its own Infrastructure and no Domain; compiled type dependencies follow the same direction;
- `Layers/EndpointSingleMessageTests`: an endpoint sends at most one command or query (a send in a loop counts as several), and in an Api project only endpoints and middleware send;
- `Modules/`: each module has Api, Application, Contracts, Domain and Infrastructure projects; a module reaches another one only through its `Contracts`, and `Contracts` references no project; building blocks reference no module; each EF model maps only its own entities with no link to another module;
- `Modules/AiAdapters/`: an optional `<Module>.Mcp` references only its own `Application` and `Contracts`, other `Contracts` and `BuildingBlocks.Api`, and only its own `Api` references it; only `*.Mcp` and `BuildingBlocks.Api` reference the MCP SDK; model packages appear only in Infrastructure and `BuildingBlocks.Integrations.*` projects ([AI adapters](#ai-adapters-inbound-and-outbound));
- `Folders/`: `KedrStore.sln` mirrors the disk (each project sits in the solution folders named like its folders, so a new module added with `dotnet sln add` lands in `src/Modules/<Module>`, not in a top-level solution folder) and every module layer project sits in `src/Modules/<Module>/`; the folder axiom in `src/` and `tests/` (at most six code files per folder, no empty or wrapper folder); no type or dump folders in `src/` (`Entities`, `Enums` and `ValueObjects` outside a Domain aggregate, `Configurations`, `DTOs`, `Validators`, `Controllers`, `Repositories`, `Models`, `Interfaces`, `Common`, `Helpers`, `Utils`, `Extensions`, `Services`, …; `Contracts/` only as a module project or `Infrastructure/Contracts/`); each handler sits alone in `Features.<Feature>.Commands|Queries.<UseCase>` and is named `<UseCase>Handler`; a use case does not use another use case's folder (shared code goes to the feature's `Shared/`); controllers sit in `Features/<Feature>/`; `*Endpoints` route groups sit in `<Module>.Api.Endpoints.<Feature>`, each `<UseCase>Endpoint` in `<Module>.Api.Endpoints.<Feature>.<UseCase>`, and an endpoint feature folder holds no other file directly; a module with endpoints has no controller left; Api uses Infrastructure only for registration;
- `Hosts/`: a host declares no module port implementation, controller or `DbContext`;
- `Application/`: every command and query answers a `Result`, and every one with client input has a validator;
- `Persistence/`: each module's EF model matches its latest migration snapshot (`ModelSnapshotTests`, no database needed);
- test sources sit in a responsibility folder and their namespace follows the path.

Not checked automatically: that ports sit in `Abstractions/` (review it).

A new module, layer, or rule is added to these tests in the same change, test first: the new architecture test must fail on the old code (Red) before the code is moved (Green), as the project's testing rules require for any behavior.

## Hosts and jobs

A host is the composition root, nothing more.

```text
Host.Api/
  Program.cs, HostServicesExtensions.cs, ModulesRegistrationExtensions.cs, SerilogExtensions.cs
  appsettings*.json, Dockerfile
  Application/                     Mediator and the Application pipeline
  Http/                            Minimal API, OpenAPI, response compression
  Network/                         forwarded headers, rate limits; TrustedProxy/ for the proxy client IP
  Security/                        authentication, authorization policies, CORS; Csrf/ for the cookie CSRF check
Host.Jobs/                         Program.cs and the job host's registration, no nested project folder
```

Registration is grouped by technical topic directly under the host; there is no `DependencyInjection/ServiceRegistration/` wrapper.

- The host calls `Add<Module>Module()` for each module and configures cross-cutting concerns (authentication, CORS, logging, health checks, OpenAPI). It does not contain readers, adapters, notifiers, or any class that knows two modules' data; such a class belongs to a module's Infrastructure behind a `Contracts` interface.
- Access policies are declared once in the host from the names in `Identity.Contracts` (or the project's access module).
- Mediator is registered once in the host (`Host.Api/Application/`), with every module's Application assembly listed: the Mediator source generator needs one `AddMediator` call with literal assemblies. This is composition, not module code; a module never calls `AddMediator` itself.
- A job or seed host (`Host.Jobs`, `Host.Seed`) only parses the command line, picks the job, and runs it. The job's logic is a use case of the module that owns the data (a command in its Application, run through Mediator or a published job interface in its `Contracts`), or a separate job project for a large one-off import.
- A job project has its own folders by step (`Source/`, `Planning/`, `Execution/`), references the owning module's `Contracts` (or, for a data import that owns no tables, that module's Infrastructure as a documented exception), and never maps another module's tables in its own `DbContext`.

## Database schema per module

- Each module owns its tables in its own PostgreSQL schema, named after the module in lower case (`content`, `crm`). Its `DbContext` calls `modelBuilder.HasDefaultSchema("<module>")`.
- Keep the module's migration history in its schema: `UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", "<module>"))`, in both runtime registration and the design-time factory.
- One module's `DbContext` maps only its own tables. Do not add foreign keys, joins, or EF navigation to another module's tables; store the other module's identifier as a value and read its data through that module's `Contracts`.
- **No entity of another module inside an entity.** An entity never holds a navigation property, a collection, or a field typed with another module's entity (for example, `OrderLine.Product` from the Catalog domain). It keeps the other module's id as the shared-kernel id type (`ProductId`, no foreign key) and a snapshot of what the owning aggregate needs at that moment (`ProductName`, `UnitPrice`), so an order still reads correctly after the product changes or disappears.
- The first migration of a new module creates its schema; check it against an empty database as the [database rules](database-rules.md) require.

## Extensibility without over-engineering

Add new behavior by adding a class, not by editing a growing chain of conditions, but only when the need is real.

| What is added | Tool | Example |
| --- | --- | --- |
| Another variant of the same action | Strategy: one port in `Application/Abstractions/`, one implementation per variant in Infrastructure, chosen through keyed DI or a registry, never a growing `switch` | Delivery providers, payment methods |
| The same behavior around every use case | A Mediator pipeline behavior in `BuildingBlocks.Application/Behaviors/` | Logging, validation, performance, transactions |
| Another reaction to something that happened | A new domain or integration event handler; across modules or to an outside system through the outbox | «Order placed» → notification, export to the accounting system |
| Switching a capability on or off without a deploy | A feature flag, only by a recorded product decision, with an owner and a removal date | Gradual rollout of a new checkout |

- **Rule of three.** Introduce the abstraction at the third variant, reaction, or copy, not before. Two cases stay a plain `if` or a short `switch`; mapping an enum to a name or a status is not a growing chain and stays a `switch` expression.
- No speculative interfaces, factories, base classes, generic repositories, or plug-in points "for the future". An interface exists only for a port (an outside dependency that Application must not know) or for a variant that already has at least two implementations.
- A pipeline behavior holds only cross-cutting plumbing; business rules stay in Domain and handlers.
- An audit reports both directions: a `switch` or `if` chain on a type or code that has reached three branches in more than one place, and an abstraction with a single implementation and no port role.

## Domain model (DDD)

Modules are bounded contexts; a module with business rules models them with aggregates. A plain reference module (lists, settings) may stay simple, but whatever it has follows the rules below. The architect checklist for these rules is `DDD-01…DDD-19`.

- **Context map.** The C4 component diagram is the context map, and the [system map](../architecture/overview/system-map.md) names every module and host; `tools/docs/check_module_maps.py` fails CI when a module, host, endpoint folder or feature card is missing from the maps. The diagram shows every module and outside system, and on every arrow how they talk (`X.Contracts` call, outbox message or event, anti-corruption layer for an outside system). Two modules never reference each other's `Contracts` both ways; one direction becomes an outbox message, or the shared part moves to its owner, with an ADR. An outside system's DTOs stay in `Infrastructure` (its integration folder); Domain and Application see only the module's own types.
- **How to check yourself.** Ask about the object: «does it have a rule that can be broken?» (for example «a shipped order cannot be cancelled», «stock cannot go below zero»). **Yes**: make it a full aggregate: methods that check the rule and return a result, children through the root, reactions through events or the outbox, unit tests of the invariants. **No** (a reference list, a setting, a log record): keep a simple class; the root marker (`IAggregateRoot` / base `AggregateRoot`) may stay for uniformity, and the factory and private setters stay, but add nothing on top: no events, domain services, extra value objects, or methods only for the sake of DDD.
- **Aggregates and roots.** An aggregate is a root and the child entities and value objects that change with it. Only the root carries `IAggregateRoot`; a child (a line, a translation, a cover, a change log row) does not. The [module map](../architecture/overview/modules.md) lists each module's aggregates. State changes only through the root's methods, which check the rule and return a result; children are reached and changed through the root (private list exposed as `IReadOnlyList`); no public setters.
- **Four aggregate rules.**
  1. *Small.* A root holds only what its invariants need. A collection that grows without limit (every order of a customer, a change history, stock movements) is not part of it; it is its own record or aggregate, or at least never loaded by ordinary commands.
  2. *Other aggregates by id only.* A domain class keeps `CustomerId`, never a `Customer` navigation; across modules the id is a value without a foreign key.
  3. *One transaction, one aggregate.* A command changes one root. Never two modules in one transaction: the other module reacts to an outbox message. Two roots of the same module in one command need a reason written in the feature's SDD (for example an atomic transfer between two stock lines); otherwise they are one aggregate or the second change is a reaction.
  4. *Repository for the root only.* A repository (or a `DbSet` written by handlers) exists for roots; children are saved through their root. A generic repository is constrained to `IAggregateRoot`, which works only while the marker is on roots alone. Queries may read any table without tracking.
- **Value objects.** A concept with rules or several fields (money, quantity, slug, phone, period) is a value object, not a bare `decimal` or `string`. It has no id, never changes after creation, and compares by value: write it as a `sealed record` or `readonly record struct` (C# gives value equality, `==` and `GetHashCode`), created through `Create(...)` that validates and returns a result. Map it with `ComplexProperty`/`OwnsOne` or a value converter.
- **Strongly typed ids.** Every aggregate root has its own id type (`OrderId`, `CustomerId`), and every reference to that aggregate uses it, so the compiler rejects a `CustomerId` where an `OrderId` is expected. Write it as a `readonly record struct` with a `Value`, mapped by an EF Core value converter or convention; a child entity whose id never leaves the aggregate may keep a plain id. An id that another module stores is a shared-kernel type in `BuildingBlocks.Domain/Identifiers/`, used by the owner and by every module that references it ([ADR-0017](../architecture/decisions/0017-shared-kernel-ids-across-modules.md)); `Contracts` keep the plain value. A repository picks one technique for ids and value objects (hand-written `record struct` or a source generator such as Vogen) and records it below.
- **Factories.** Constructors are `private` (the parameterless one is for EF Core). An aggregate or value object is created by a static factory method on the type (`Order.Create(...)`, `Supplier.CreateFromKeepinCrm(...)`) that checks the input and returns `Result<T>`; several ways of creating get several named methods. A separate factory class or domain service exists only when creation needs several aggregates or outside data. This is not the speculative factory forbidden under extensibility.
- **CQRS level.** Level 1 (CQRS-lite) is the default: commands change state through the aggregate with one `SaveChanges`, queries never write and read straight into DTOs (`AsNoTracking`, `Select`). Level 2, a separate read table or projection, only for a concrete slow screen when indexes no longer help, with the measurement and the refresh method in an ADR; the read model class lives on the read side (Application or Infrastructure), not in Domain. KedrStore has one: the product lists ([ADR-0015](../architecture/decisions/0015-product-list-read-table.md)). Level 3, a separate read database or search engine, only when reads are very heavy or a special search is needed, and only with the owner's recorded consent to eventual consistency. A plain CRUD module (reference list, settings) gets no CQRS beyond the standard use-case folders: no read models or extra layers.
- **Reactions between aggregates and modules.** KedrStore has no domain events (the unused scaffold was removed in #247). A handler that needs another module or an outside system to react writes a transactional outbox message in the same transaction (`OneCMessageId` on `Order`, quick orders to Telegram); the scheduler tick delivers it and the handler of the message is idempotent. Add domain events only with an ADR.

- **KedrStore aggregates.** The [module map](../architecture/overview/modules.md) lists every module's aggregates. Children changed only through their root: product translations (`Product`), site model axes (`ProductGroup`), attribute values (`CatalogAttribute`), alias category values and meanings (`AttributeAlias`), the legacy article cover (`Article`), order and draft lines. Kept as their own records, decided with the self-check: prices, category texts, site model texts and members, category attributes and product attribute values and reviews are edited one at a time on their own screens or written row by row by the 1C sync, and no rule spans them and their owner; slug history, requisites changes and the work log are append-only records.
- **Commands that write two roots of one module (rule 3, reasons recorded).** Each is one atomic step whose result must not be half-saved, and each is idempotent when repeated: `ChangeSlugHandler` (the slug and its history entry, so an old URL always redirects), `UpdateCompanyRequisitesHandler` (requisites and their change record), `ProductGroupBuilder` (a site model and its members), the 1C and CDN syncs and imports (`SyncOneCProductDetailsJob`, `ImportCatalogAttributesJob`, `RecognizedProductWriter`, `MigrateLegacySlugsJob`, `SyncCdnMediaJob`), which upsert many records of one module in one batch. A new command that writes two roots adds itself here with its reason.
- **KedrStore choice for ids and value objects.** Id and value-object types are hand-written `readonly record struct` / `sealed record` types; the project no longer uses Vogen (the last Vogen types, Catalog's `ProductId`, `ProductCategoryId`, `PriceTypeId` and `CategoryPath`, were rewritten on 2026-11-18). Kernel ids: `UserId` (`Guid`), `MediaFileId` (`long`), `ProductId`, `ProductCategoryId` and `PriceTypeId` (`int`, the 1C code), mapped in every `DbContext` by `configurationBuilder.AddKernelIds()` (`BuildingBlocks.Infrastructure/Persistence/KernelIdConventions.cs`); Application wraps an incoming plain value with `<Id>.FromStorage(...)` and the domain checks it, reads `.Value` in projections and port calls, and compares typed ids in queries.

## Errors

Business outcomes travel as results; exceptions are only for the unexpected.

- **One error type.** The shared kernel defines `Error(Code, Message, Type)` with `ErrorType` = `Validation`, `NotFound`, `Conflict`, `Forbidden` (and `Unexpected`). Each module's Domain keeps its errors in static `<Aggregate>Errors` classes with stable codes such as `Orders.AlreadyShipped`. Domain and Application never mention HTTP: no status codes, `IResult`/`IActionResult`, `HttpContext`, or `BadHttpRequestException`.
- **Results, not exceptions, for business rules.** Every business rule in Domain, from "name is required" and "too long" to "only a draft can be published", reports a typed error through a result (`order.Cancel()` returns `Result`, a factory returns `Result<Order>`); the handler returns that error. Throw only for programming errors (`ArgumentNullException` guards, an impossible state) and real failures (database down, missing configuration). Do not throw a business exception and catch it in a controller or pipeline behavior to turn it into a status code.
- **One mapper.** Exactly one place in the shared Api layer maps `ErrorType` to HTTP: `Validation` 400, `NotFound` 404, `Conflict` 409, `Forbidden` 403, anything else 500. Endpoints call it; they never pick status codes from a result themselves and never wrap handlers in `try`/`catch`. The error body is `ProblemDetails` (validation errors under `errors` by field).
- **One global exception handler.** The host registers `AddProblemDetails()`, `AddExceptionHandler<GlobalExceptionHandler>()`, and `UseExceptionHandler()`. The handler logs the exception and answers 500 as `ProblemDetails` with the `traceId`; the client never gets the exception text or a stack trace (the developer page is for local development only). A job host logs a failed run and exits non-zero.
- **Language.** Messages a user can see (validation and business errors) are written in the users' language; codes and logs stay in English.

## Validation

- Server validation is mandatory. Frontend validation is only for user experience and is never a reason to skip a server check.
- Every command and every query that accepts client input has a FluentValidation validator (`<UseCase>Validator`) in the use-case folder. `ValidationBehavior` runs it before the handler and turns failures into a `Validation` error with the field name.
- Validators check the shape of the input: required fields, lengths, ranges, formats, and paging limits. Business invariants and state checks stay in Domain or the handler; do not query the database from a validator unless the project documents an exception.
- Validation messages are in the users' language: set FluentValidation's `LanguageManager` culture for the built-in messages, and write custom `WithMessage` texts in that language.
- Do not repeat validator rules in endpoints or request models.
- A message whose only input is a flag (`bool`) or nothing needs no validator. The architecture test `ValidatorCoverageTests` fails when any other command or query has none; its pending list mirrors the known deviation below.
- Rules shared by several use cases live in one place: a validator of the shared request type in `Features/<Feature>/Shared/` used through `SetValidator`, or rule-builder extensions in `Application/Shared/` (for example the content language and the looked-up slug).

## KedrStore specifics

- Business modules: `Catalog`, `Sales`, `Identity`, `Content` (site articles; schema `content`), `Media` (CDN picture library; schema `media`), `Work` (staff tasks and activity log; schema `work`). Projects live in `src/Modules/<Module>/<Module>.<Layer>/`; `src/` holds only `Bootstrapper/`, `BuildingBlocks/` and `Modules/` (architecture test `FolderStructureTests`), and the solution view mirrors these folders.
- `Host.Api` calls `Add<Module>Module()` for each module in `src/Bootstrapper/Host.Api/ModulesRegistrationExtensions.cs`; each module defines it in `<Module>.Api/DependencyInjection/<Module>Module.cs`. `Host.Jobs` registers module Infrastructure and jobs (`AddCatalogJobs()`) in `src/Bootstrapper/Host.Jobs/JobsHostServicesExtensions.cs`.
- Access policy and role names are in `Identity.Contracts/Authorization` (`PolicyNames`, `RoleNames`); every module's Api uses them from there.
- Architecture tests list business modules in `BusinessModules` in `tests/ArchitectureTests/Modules/ProjectModuleIsolationTests.cs`; add the new module there.
- All modules share one database and run migrations through `Host.Jobs --job=migrate` ([operations](../operations/data/migrations-and-seeding.md)).

## Known deviations

Existing code that does not follow these rules yet. Do not copy it into new modules. The restructuring that removes the first rows runs in stages (owner decision 2026-11-14); each stage removes its row.

| Where | Deviation | Plan |
| --- | --- | --- |
| `Catalog.Application`, `Content.Application`, `Media.Application`, `Sales.Application`, `Work.Application` | Reference EF Core directly: handlers query the module's read `DbContext` interface (`DbSet`, `EF.Functions.ILike`); `Catalog.Application` also references import packages (ClosedXML, Newtonsoft.Json, Slugify, Npgsql) | Folder restructuring moves import and job code to Infrastructure; the read-`DbContext` pattern stays until a separate decision |
