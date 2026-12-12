# Platform 011: SEO MCP server (plan)

**Status:** planned, not started. The owner paused it on 2026-11-26 until the SEO fields and settings are finished; re-check the fields (category and model texts, site SEO settings) before specifying. **Modules:** Catalog and Content (their `Catalog.Mcp` and `Content.Mcp` projects), Identity (sign-in).

This page is the plan only. Each step becomes its own specification before implementation. Where the tools live and how the connector signs in is decided by [ADR-0019](../../../architecture/decisions/0019-ai-adapters-mcp-project-and-model-clients.md); the remaining lasting choices (the interface) get an ADR with a C4 update when they are made.

## Goal

Let an SEO person work on category and model texts from Claude: list pages that need work (the data of [«SEO-огляд»](../010-seo-review/README.md)), propose a title, a description and a body text, and apply it as a saved text. The model is paid by the person's own Claude subscription; Kedr pays no AI bill (the AI provider stays switchable by configuration if an own AI feature appears later).

## Principles

- The tools live in each module's optional `Mcp` project (`Catalog.Mcp`, `Content.Mcp`), and `Host.Api` maps one `/mcp` endpoint ([AI adapters](../../../standards/module-rules.md#ai-adapters-inbound-and-outbound)). A tool sends one of its module's commands or queries; rules, validation and limits (title 70, description 160) are not copied.
- Rights are the signed-in person's (role Seo, Admin), never a service account. claude.ai connectors need OAuth; a static bearer works only in Claude Code. Per ADR-0019, Identity serves OAuth 2.1 (metadata, dynamic client registration, PKCE) and the client's token is an ordinary session; step 1 designs it over Kedr's cookie and bearer sign-in.
- Reads first. A write tool is an explicit action of the person: it saves a text with the existing version check (`xmin`) and `UpdatedBy`.
- Kedr has no audit log yet («Журнал дій» exists only in Brevi): step 1 decides how every tool call is recorded (who, tool, when, result).
- Own rate limit policy for the endpoint ([rate limit rules](../../../standards/rate-limit-rules.md)); an idempotency decision for each write tool ([idempotency rules](../../../standards/idempotency-rules.md)).

## Steps

| Step | What |
| --- | --- |
| 1 | Specification: tools, rights, sign-in for the connector, audit, rate limit, ADR, C4 |
| 2 | Read-only tools: the SEO review list, one page's current texts, the site SEO settings |
| 3 | Write tools: save a category text or a model text |
| 4 | **MCP Apps** (below) |
| 5 | Audit, feature card, maps |

## Step 4: MCP Apps

[MCP Apps](https://github.com/modelcontextprotocol/ext-apps) is an official MCP extension (stable specification 2026-01-26): a tool points to a small HTML page (`ui://` resource) that Claude shows in a sandbox inside the chat, and the page can call the server's tools. It is free and open (Apache 2.0); the cost is one view per screen, tests and a security review.

Planned views:

| View | Why a page and not text |
| --- | --- |
| **Title and description preview** with the search snippet, character counters (70 and 160) and the buttons «Застосувати» and «Скасувати» | the person sees the result and the limits and confirms with one press; the page calls the save tool |
| **SEO review table** (page, language, issue) with a filter by issue | the person picks the next page to fix without reading a long text list |

Conditions:

- Each tool keeps a text result; the server checks the client capability and returns text for clients without MCP Apps.
- The save tool used by the page is hidden from the model (`visibility: ["app"]`) only if the text tool for the model stays a draft; otherwise both see it. Decided in step 1 with the audit rule that every write names who confirmed it.
- No network access for the page (empty CSP); tool data is shown with `textContent`, never as HTML; the page uses the person's own token only.
- The .NET package `ModelContextProtocol.Extensions.Apps` is experimental: pin the version and record it in the ADR.
- Tests: page logic with a fake host, server tests for `_meta.ui` and the text fallback, one manual check in Claude with the date written down. Whether Claude renders a page for a self-added custom connector is not confirmed in Anthropic's announcement: test a small view before specifying step 4 in full.

Knowledge base: obsidian `AIIntegration` decision D56 (what MCP Apps is, how to build it, security, tests, cost).
