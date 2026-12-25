# ADR-0020: Access is a permission per admin section, stored with the role in the database

- Status: accepted
- Date: 2026-12-16 (owner approved the «Ролі та доступ» concept)
- Owner: Виталий (project owner)
- Amends: [ADR-0007](0007-cookie-session-and-mobile-tokens.md) (authorization part)

## Context

Access was four fixed roles (Admin, Seo, Manager, User) and named policies in `Host.Api` that list roles (`CanManageProducts`, `CanManageSiteCatalog`, …). Giving a person a different mix (for example a warehouse worker who sees products but not customers) needed a code change and a deploy. The owner asked for the admin page «Система → Ролі та доступ»: create and delete roles and tick, per admin section, view, edit and delete, plus a few special actions.

## Alternatives considered

- Keep role policies and add more roles in code: rejected; every new mix is a release, and the admin cannot change it.
- Permissions as ASP.NET Identity role claims (`AspNetRoleClaims`): rejected; claims are copied into the cookie and the mobile token, so a change waits for every session to renew, and the table has no row version or audit fields.
- A policy per permission code registered at startup: rejected; ~80 policies, and the action still has to be chosen per endpoint by hand.
- One requirement per endpoint group: the section, with the action taken from the HTTP method and the codes read from the database per request through a short cache (chosen).

## Decision

- The permission catalog is code in Identity Domain (`PermissionCatalog`): sections follow the admin menu, each with the actions it has endpoints for, and special actions `extra.*`. Other modules use only the codes in `Identity.Contracts/Authorization/PermissionCodes`.
- A staff role is the aggregate `StaffRole` in `identity."StaffRoles"`: title, description, locked flag and the closed set of codes (`text[]`; edit implies view, delete implies edit). It is paired by id with an `AspNetRoles` row whose name (`Admin`, `Seo`, `Manager`, or `role-<guid>`) stays the role claim, so renaming a role never touches sessions. «Адміністратор» is locked and has every code, also of sections added later (since 2026-12-25 without the SEO changes, which only the second locked role «SEO-адмін» holds: [identity/004](../../specs/identity/004-seo-administrator/README.md)).
- An endpoint group says `RequirePermission(section, readers…)` (from `BuildingBlocks.Api`); `GET`/`HEAD` check `view`, `DELETE` `delete`, other methods `edit`; a reader section's `view` also opens reads; `WithPermissionAction` overrides the action; `RequireAnyPermission` checks special actions. The Identity module's handler reads the role claims and asks a reader that keeps every role's codes for 60 seconds per instance (ADR-0016 read cache), dropped on save in that instance.
- The migrate job seeds Admin, Seo and Manager once with the access they had; an edited role is never overwritten. `/api/auth/session/me` returns the caller's codes so the admin hides what it cannot use.
- Only `RequireAdminRole` (the administrator's own email and password) and `Staff` (any staff role) remain named policies. An architecture test fails a staff group without a permission and any check of the Seo or Manager role by name.

## Why

The owner changes access in the admin without a release; one rule (the method gives the action) covers ~90 endpoints without listing each; the check stays in one handler; and the codes are short-lived in memory, so a change reaches every instance within a minute without touching sessions.

## Consequences

- A new admin page adds a section to the catalog and its group's `RequirePermission`; existing roles get it only when the administrator ticks it (Admin always has it).
- Every staff request reads the role codes from memory; a cold instance makes one small query per minute.
- Rolling back the code brings the fixed role policies back; roles created meanwhile give no access under the old code.
- The kedr-web admin hides menu items and buttons by `permissions`; the API stays the authority.
