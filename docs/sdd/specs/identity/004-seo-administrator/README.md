# Identity 004 — SEO administrator

**Status:** implemented 2026-12-25 (owner's request). **Module:** Identity; the checks also sit in Catalog and Content. **Builds on:** [identity/003](../003-role-permissions/README.md), [ADR-0020](../../../architecture/decisions/0020-permissions-per-section-from-the-database.md).

## Goal and boundaries

The owner wants one role, «SEO-адмін», to be the only one that changes SEO. That role keeps everything an administrator has. Every other role, «Адміністратор» included, still sees the SEO pages and texts but cannot change them.

Given an administrator, when they open «SEO сторінок», then they read it, and a save answers 403; given a «SEO-адмін», the same save passes.

Out of scope: moving a person to the role (an administrator does it in «Користувачі»); the catalog structure (names, placement, visibility, attributes), which stays with `extra.site-structure`.

## Rules

- R-1: the **SEO changes** are `site.page-seo:edit`, `site.seo-settings:edit`, `site.redirects:edit`, `site.redirects:delete` and the special action `extra.seo` (`PermissionCatalog.SeoCodes`).
- R-2: `SeoAdmin` «SEO-адмін» is a second locked role: it holds every permission, now and for sections added later. `Admin` stays locked and holds every permission except the SEO changes. Both count as administrators: own email and password, other administrators' accounts.
- R-3: no other role can hold an SEO change. The role page's catalog does not offer them, a save with one answers 400, a copied role leaves them out, and a code stored in a role before this change gives nothing.
- R-4: `extra.seo` covers what is part of a wider page: the address of a category, product, model and article; a category's SEO texts and FAQ («SEO та тексти») and search settings («Пошук і поширення»); a model's SEO title and description; an article's SEO title and meta description. A model or article form also carries texts others may edit, so a caller without the right sends its SEO fields as they are stored; a changed one answers 403 and nothing is saved. A new article gets its address from the title.
- R-5: only an administrator gives an administrator role, and only in «Користувачі»; it cannot be the replacement when a role is deleted.

## Design

`PermissionCatalog` gains `SeoCodes` and `AssignableCodes`; `StaffRoleDefaults.LockedCodes(key)` gives the set of a locked role; `StaffRole` filters stored codes, so no data migration is needed and a rollback restores the previous access. `RoleSeeder` (migrate job) creates the role once. Endpoints use `RequireAnyPermission(PermissionCodes.Specials.Seo)`; the two mixed forms pass `CanEditSeo` in the command, and the aggregates compare the texts (`ProductGroupText.ChangesSeo`, `ArticleTranslation.ChangesSeo`).

Contract: no new operation; articles document 403. Rate limits and idempotency: unchanged, existing signed-in writes that set target values.

Rollout: backend first, then the admin and the mobile app (it lets staff in by role key), then an administrator gives the role in «Користувачі». Between the deploy and that step nobody can change SEO.

## Tests

- Unit: `StaffRoleTests`, `PermissionCatalogTests`.
- Integration: `RolesApiTests`, `RoleDeletionApiTests`, `CatalogStableUrlsApiTests`, `CategorySearchSettingsApiTests`, `AdminSiteModelsApiTests`, `ArticlesApiTests`, `PageSeoApiTests`, `SiteSeoSettingsApiTests`, `SiteRedirectsApiTests`.

## Final audit (backend-code-audit, 2026-12-25)

Step 0: [quality targets](../../../architecture/overview/quality-targets.md) unchanged; the check adds an in-memory lookup to two form saves, no new query.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-1 | Medium | deleting a role could move its users to a locked administrator role without the check that the actor is an administrator | fixed: R-5, `RoleDeletionApiTests` |

No other findings: folder axiom and module boundaries (architecture tests), other modules see only `Identity.Contracts` codes, rules live in the aggregates, one `SaveChanges` per command, no migration, no new personal data or cost.
