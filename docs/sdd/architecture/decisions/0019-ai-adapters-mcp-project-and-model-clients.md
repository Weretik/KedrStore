# ADR-0019: AI adapters have fixed places: MCP tools in an optional `<Module>.Mcp` project, model clients in Infrastructure

- Status: accepted
- Date: 2026-12-10
- Owner: Виталий (project owner)
- Amends: [ADR-0004](0004-contracts-and-business-folders.md) (the module shape)

## Context

AI features reach a module from two sides. An AI client (Claude in claude.ai, Claude Desktop, the Claude mobile app, Claude Code, ChatGPT, another agent) may call our application through the Model Context Protocol (MCP): a server lists tools (a name, a description for the model, a JSON schema of the arguments), and the client's model decides which tool to call. And our application may call a model itself (`IChatClient`, a provider SDK) to parse a document, draft an order or write a text. KedrStore has neither today; the SEO MCP server for categories and products and the AI order draft are planned, so the place is fixed before the first one.

Without a written place each feature would invent its own: tools in the host, an `Mcp/` folder in an `Api` project, one shared `Assistant` module, or a model client in a handler. The same decision was first taken for the owner's home-app (ADR-0054 and ADR-0055 there) and is shared by every backend that follows the [module rules](../../standards/module-rules.md#ai-adapters-inbound-and-outbound).

The direction decides the layer. An MCP server is an **inbound adapter**: an outside client calls the application, as a browser calls a Minimal API endpoint. It is not infrastructure. Infrastructure holds the **outbound adapters**, the ones the application calls (PostgreSQL, 1C, Telegram, the CDN, an AI provider).

## Decision drivers

1. **Module autonomy:** a module carries all its entry points with it; switching a module off or moving it into its own service is done in one place.
2. **No exceptions to the module rules:** a module uses another one only through its `Contracts`, and CI checks it.
3. **No new deployable** for a few tools: the same API host serves them.
4. **A small blast radius of the SDKs:** the MCP SDK and model SDKs are new and change often; few projects depend on them.

## Options considered

| Option | Meets the drivers | Main risk |
| --- | --- | --- |
| **A. Optional sixth project `<Module>.Mcp` per module that offers tools** | 1 ✅ 2 ✅ 3 ✅ 4 ✅ | more small projects in the solution |
| B. An `Mcp/` folder inside each `<Module>.Api` | 1 ✅ 2 ✅ 3 ✅ 4 ⚠️ | every `Api` depends on the SDK; the agent entry point hides among endpoints |
| C. One `Assistant` module with all tools; each module exposes a port in `Contracts` | 1 ❌ 2 ✅ 3 ✅ 4 ✅ | changing or removing a module also means editing `Assistant` |
| D. One `Mcp` project that references every module's `Application` | 1 ❌ 2 ❌ 3 ✅ 4 ✅ | a permanent exception to the module boundaries |
| E. A separate MCP service over the REST API | 1 ⚠️ 2 ✅ 3 ❌ 4 ✅ | a second deployable and a second sign-in |

For the outbound side the alternatives were a model client called straight from a handler (Application depends on a provider SDK, tests need the network) or a client in the host (the host holds business code); both break the existing ports rule.

## Decision

**Option A for inbound, the ports rule for outbound.**

- **Inbound (an AI client calls us): `<Module>.Mcp`.** A module that offers tools gets an optional sixth project. It references only its own `Application` and `Contracts`, other modules' `Contracts` (for example `Identity.Contracts` for the current user and policy names), `BuildingBlocks.Api` and the MCP SDK (`ModelContextProtocol.AspNetCore`). A tool class is a thin adapter, like an endpoint: arguments → one command or query → `ISender` → tool result through the shared `Result` mapping. No business rule, validation or query lives in it.
- **Registration.** `<Module>.Mcp` has one `Add<Module>Mcp()` that registers its tool classes; `Add<Module>Module()` in `<Module>.Api` calls it, which is the only reference to an `Mcp` project. The host maps one endpoint, `/mcp`, through the shared setup in `BuildingBlocks.Api/Mcp/` (Streamable HTTP, stateless, a call filter that logs every call, `Result` to tool result, the MCP rate limit policy, the authorization policy) and keeps no list of tools: removing a module, or its `Mcp` reference, removes its tools.
- **Tools.** Each tool has a `Description` written for the model and a `snake_case` name; a read tool is marked read-only; a write tool makes a draft or a reversible change that a person confirms; a delete tool needs its own decision in the feature spec. Tools run with the signed-in user's permissions; the user or company never comes as an argument from the model.
- **Sign-in for a remote server.** Remote MCP clients (claude.ai, Claude Desktop, the mobile app, ChatGPT connectors) need OAuth 2.1, a static key is not an option for them. The application's own identity module is the authorization server: protected resource metadata (RFC 9728) and authorization server metadata, dynamic client registration (RFC 7591) with redirect hosts on an allowlist, the authorization code flow with PKCE `S256` only and public clients only, and a one-time code that is short-lived, hashed and bound to the client, redirect URI, PKCE challenge and user. The access token is an ordinary session of that user, so it has the same lifetime, permissions and revocation as a browser sign-in. The OAuth endpoints are anonymous by design, use the sign-in rate limit policy, and are listed in the anonymous-endpoint tests. An outside identity provider is chosen only with its own ADR.
- **Outbound (we call a model): Infrastructure behind a port.** Application declares the port in `Abstractions/` with the module's own types (`IDocumentRecognizer`, `IOrderTextReader`); the client (`IChatClient` from `Microsoft.Extensions.AI`, or a provider SDK) and its options live in `<Module>.Infrastructure/Integrations/<Provider>/`, or in a shared `BuildingBlocks.Integrations.<Provider>` project when several modules use one provider. When the provider needs its own data (settings, prompts, monthly usage and a budget), it is a module of its own whose `Contracts` expose the port and whose Infrastructure holds the client; other modules reach it through those `Contracts`, like any module. Tools that we give to the model (`AIFunction`) wrap the module's use cases the same way MCP tools do: one command or query each, no rule of their own.
- **SDK boundary.** Only `*.Mcp` projects and `BuildingBlocks.Api` reference the MCP SDK; only Infrastructure and `BuildingBlocks.Integrations.*` projects reference model packages (`Microsoft.Extensions.AI*`, `Microsoft.Agents.AI*`, `OpenAI`, `Azure.AI.OpenAI`, `Anthropic*`, `Google.GenAI`).

## Consequences

- **Better:** AI clients can use a module's data with no new service; each module stays self-contained; the AI layers are checked by tests like every other layer.
- **Worse / accepted cost:** one more project per module with tools; one more package to keep current (Dependabot covers it); OAuth code in the identity module is security code and needs careful tests and a review.
- **Follow-up:** the first module with tools adds the shared `BuildingBlocks.Api/Mcp/` setup, the `/mcp` mapping, the MCP rate limit policy, the OAuth endpoints and the reflection tests below; the C4 container diagram gains the AI client as an external actor in the same change.

## How it is checked

- Now, in `tests/ArchitectureTests/Modules/AiAdapters/`: an `Mcp` project references only its own `Application`, `Contracts` and `BuildingBlocks.Api`; only the module's own `Api` references its `Mcp`; only `*.Mcp` and `BuildingBlocks.Api` reference the MCP SDK; model packages appear only in Infrastructure and integration projects.
- With the first tool: every tool has a description and a `snake_case` name, no tool deletes without a recorded decision, the MCP endpoint has its rate limit policy, and the OAuth endpoints are in the anonymous-endpoint list.

## Revisit when

- A module moves into its own service (its `Mcp` project moves with it; `/mcp` may need a gateway).
- More than about 30 tools, or tools that need several modules at once (then reconsider a composing layer).
- The MCP authorization specification changes what clients expect.
