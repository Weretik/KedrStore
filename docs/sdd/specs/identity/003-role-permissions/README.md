# Identity 003 — Roles and permissions edited in the Admin

**Status:** backend implemented 2026-12-16, Admin page next (owner approved the concept «Ролі та доступ» and said «давай внедряй годиться»). **Module:** Identity. **Decision:** [ADR-0020](../../../architecture/decisions/0020-permissions-per-section-from-the-database.md).

## Goal and boundaries

The owner wants an administrator to create and delete roles and to choose, for each role, which Admin sections it may view, edit and delete, plus a few special actions. The page is «Система → Ролі та доступ» in the Admin; the concept is the canvas «Ролі та доступ — концепт».

Given an administrator, when they give the role «Склад» only «Каталог → Товари: перегляд», then a user with that role sees the products and gets 403 on any change, and the change reaches the user's next request within a minute without signing in again.

In scope (backend, stage 1): the permission catalog, roles stored with their permissions, permission checks on every Admin endpoint instead of fixed role policies, role API (list, read, create, change, delete with moving users), any staff role in «Користувачі», permissions in `GET /api/auth/session/me`, a migration that gives Admin, SEO and Manager exactly today's access.

Out of scope: the Admin page and menu by permissions (stage 2, kedr-web), hiding buttons and the mobile sign-in by permission (stage 3), per-record ownership rules (my own tasks stay as they are), the site customer role `User`.

## Rules

- R-1: a permission is a **section** with an **action** (`view`, `edit`, `delete`) or a **special action**. The catalog is fixed in code ([catalog](#permission-catalog)); a section lists only the actions it has endpoints for. Codes are `<section>:<action>` (`catalog.products:edit`) and `extra.<name>` (`extra.mobile-app`).
- R-2: `edit` includes `view`, `delete` includes `edit` and `view`. Saving a role stores the closed set: ticking «Видалення» stores all three.
- R-3: a role has a title (2–60 characters, trimmed, unique without regard to case), an optional description (up to 200), and its permissions. A code outside the catalog is refused.
- Changed by [identity/004](../004-seo-administrator/README.md): the SEO changes belong to the second locked role «SEO-адмін» only.
- R-4: «Адміністратор» (`Admin`) is a locked system role: it has every permission, now and for sections added later, and it cannot be renamed, changed or deleted. Other roles, built-in ones included, can be changed and deleted.
- R-5: an endpoint states its section; the action comes from the HTTP method: `GET`/`HEAD` → `view`, `DELETE` → `delete`, any other → `edit`. An endpoint whose `DELETE` only undoes an edit states `edit` (restore a product attribute, take a product out of a model, remove a staff avatar). A read that another section's page needs names those sections as extra readers (`view` of any of them is enough).
- R-6: a user's permissions are the union over their staff roles. A user without a staff role has none. Changes reach every API instance within 60 seconds (a per-instance cache) and the changing instance at once.
- R-7: deleting a role that users have needs a replacement staff role; the users get it in the same save, and their sessions pick it up within 5 minutes (security stamp, as for «Змінити роль»). A role without users is deleted without one. The replacement cannot be the deleted role.
- R-8: the first deploy keeps today's access ([defaults](#defaults-after-the-migration)); the migrate job seeds the built-in roles once and never overwrites an edited role. One deliberate change: Manager also reads the catalog «SEO-огляд» (the admin menu showed it to managers, but its catalog half answered 403).
- R-9: only users with `system.roles` may read or change roles (`view` to read, `edit` to create and change, `delete` to delete). Only the locked Admin role may give a user the Admin role or change an administrator (unchanged rule of the Users page).
- R-10: `/api/auth/session/me` returns `permissions`, the codes of R-6 (every code for an administrator), next to `roles`, and `roleTitle`, the title of the user's strongest staff role (the locked one first, then by title; null without a staff role). `/api/profile` returns `roleTitle` too, so the admin names a role made in «Ролі та доступ» by its title.

## Permission catalog

| Group | Section | Code | Actions | Endpoints |
| --- | --- | --- | --- | --- |
| Огляд | Огляд | `overview` | view | `/api/admin/{catalog,content}/overview`, `/api/admin/order-workspace/overview` |
| Продаж | Замовлення | `sales.orders` | view, edit, delete | `/api/admin/order-workspace` |
| | Історія замовлень | `sales.history` | view, edit | `/api/admin/orders` |
| | Замовлення з сайту | `sales.site-orders` | view, edit | `/api/admin/quick-orders` |
| | Клієнти | `sales.customers` | view, edit | `/api/admin/customers` |
| Каталог | Товари | `catalog.products` | view, edit | `/api/admin/products`, `/api/admin/product-groups`, `/api/admin/retail-prices` |
| | Моделі, перевірка, ознаки | `catalog.showcase` | view, edit | `/api/admin/site-models`, `/api/admin/catalog-attributes`, `/api/admin/products/{id}/attributes` |
| | Категорії | `catalog.categories` | view, edit, delete | `/api/categories` |
| | Типи цін | `catalog.price-types` | view, edit | `/api/admin/price-types` |
| | Склади (2026-12-28) | `catalog.warehouses` | view, edit | `/api/admin/warehouses`; `/api/admin/warehouse-stocks` belongs to `catalog.products`, read also by `sales.orders` and this section |
| | Медіа | `catalog.media` | view, edit, delete | `/api/admin/media/{folders,files}` |
| Сайт | Головна сторінка | `site.home` | view, edit, delete | `/api/admin/content/home` |
| | Співпраця | `site.wholesale` | view, edit | `/api/admin/content/wholesale` |
| | Статті | `site.articles` | view, edit, delete | `/api/admin/articles` |
| | Контакти | `site.contacts` | view, edit | `/api/admin/content/contacts` |
| | Документи | `site.documents` | view, edit, delete | `/api/admin/content/documents` |
| | Галерея | `site.gallery` | view, edit, delete | `/api/admin/content/gallery` |
| | SEO сторінок | `site.page-seo` | view, edit | `/api/admin/content/page-seo` |
| | Налаштування SEO сайту | `site.seo-settings` | view, edit | `/api/admin/content/seo-settings` |
| | SEO-огляд | `site.seo-review` | view | `/api/admin/{catalog,content}/seo-review` |
| | Переадресації | `site.redirects` | view, edit, delete | `/api/admin/content/redirects` |
| Робота | Мої задачі | `work.tasks` | view, edit, delete | `/api/work` (own tasks only, unchanged) |
| Звіти | Аналіз продажів | `reports.sales` | view, edit | `/api/admin/reports/sales` |
| Система | Реквізити | `system.requisites` | view, edit | `/api/admin/content/requisites` |
| | Користувачі | `system.users` | view, edit | `/api/admin/users` |
| | Співробітники 1С (2026-12-28) | `system.one-c-employees` | view | `/api/admin/one-c-employees` |
| | Ролі та доступ | `system.roles` | view, edit, delete | `/api/admin/roles` |
| | Звіт роботи | `system.work-report` | view, edit | `/api/admin/work` |
| | Фонові задачі | `system.background-tasks` | view, edit | `/api/admin/scheduling/tasks` |

Special actions: `extra.mobile-app` «Мобільний застосунок «Кедр Менеджер»» (`/api/mobile/sync/*`), `extra.site-structure` «Адреси сторінок і структура каталогу на сайті» (today's `CanManageSiteCatalog`: slugs, site names and visibility, category placement, attribute changes, deleted rows), `extra.retail-prices` «Роздрібні ціни з Excel» (import and unlock under `/api/admin/retail-prices`, together with `catalog.products:edit`), `extra.purchase-prices` «Закупівельна ціна в картці товару» (2026-12-28, the purchase price in `/api/admin/products/{id}/prices`; no role but the locked ones has it by default). `/api/admin/content/site-refresh` needs `edit` of any `site.*` section. Extra readers (R-5): products are read by `catalog.showcase`, `catalog.categories`; categories by `catalog.products`, `catalog.showcase`; media by `catalog.products`, `catalog.showcase`, `catalog.categories`, `site.articles`, `site.gallery`, `site.home`. Also: product groups by `catalog.showcase`; site models and attributes by `catalog.products`, `catalog.categories`; product attributes by `catalog.products`; customers by `sales.orders`, `sales.history`, `sales.site-orders`; order history by `sales.orders`; the order workspace by `sales.history`; the staff list (`GET /api/admin/users`) by `system.work-report`. The «Огляд» part of the order workspace needs `overview`.

Not by section: `/api/profile` (any staff role; own email and password stay Admin only), `/api/sales/{lang}/catalog` and the public site API (unchanged).

## Defaults after the migration

| Role | Permissions |
| --- | --- |
| Адміністратор (`Admin`) | all (locked) |
| SEO-спеціаліст (`Seo`) | every section except «Звіти» and «Система», without `catalog.media:delete`; `extra.mobile-app`, `extra.site-structure`, `extra.retail-prices` |
| Менеджер (`Manager`) | the same as SEO without `extra.site-structure` |

This is today's access: `CanManageProducts`, `CanManageOrders`, `CanManageContent`, `CanManageMedia` and `/api/work` were Manager, Seo and Admin; `CanManageSiteCatalog` Seo and Admin; reports, users, requisites, background tasks, work report and media deletes Admin only.

## Design

| Layer | Files (planned) |
| --- | --- |
| Domain | `Roles/StaffRole.cs` (root: title, description, locked flag, permissions; R-2…R-4), `StaffRoleId.cs`, `RoleTitle.cs`, `Permission.cs` (value object: code), `StaffRoleErrors.cs`; `Roles/Catalog/{PermissionCatalog.cs, PermissionSection.cs, PermissionAction.cs}` (R-1); the unused `Authorization/PermissionNames.cs` is removed |
| Contracts | `Authorization/PermissionCodes.cs` (section and special codes other modules put on endpoints); `PolicyNames` keeps `RequireAdminRole` and gains `Staff` |
| Application | `Features/Roles/Queries/{GetRoles, GetPermissionCatalog}`, `Features/Roles/Commands/{CreateRole, ChangeRole, DeleteRole}`; `Abstractions/Roles/{IStaffRoleRepository, RoleSaveOutcome, IStaffRoleQueries, IRolePermissionsReader, StaffAccess}`; users: `StaffRoles` static list replaced by the stored roles |
| Infrastructure | `Persistence/Roles/{StaffRoleConfiguration, StaffRoleColumns, StaffRoleRepository}` (table `identity.StaffRoles`; the repository also keeps the paired `AspNetRoles` row, moves users and renews their security stamps), `Persistence/IdentityDesignTimeDbContextFactory`, migration `RolePermissions` (table only), `Seeding/RoleSeeder` (rows for Admin, Seo, Manager per R-8), `Roles/{CachedRolePermissionsReader, StaffRoleQueries, StaffRoleDirectory}` |
| BuildingBlocks.Api | `Authorization/{PermissionRequirement, PermissionActionMetadata, PermissionEndpointExtensions, PermissionHttpContextExtensions}`: `RequirePermission(section, readers…)`, `RequireAnyPermission(codes…)`, `WithPermissionAction(action)`, `http.HasAnyPermissionAsync(code)`; no module reference |
| Api | `Authorization/{PermissionAuthorizationHandler, PermissionCheck}` (the check of R-5, R-6; `PermissionCheck` is pure); `Endpoints/Roles/{GetRoles, GetPermissionCatalog, CreateRole, ChangeRole, DeleteRole}` under `/api/admin/roles`, tag `AdminRoles`; every module's endpoint groups switch from `RequireAuthorization(PolicyNames.X)` to `RequirePermission(...)` per the catalog |
| Host.Api | `AuthorizationPoliciesRegistrationExtensions`: role policies replaced; `RequireAdminRole` (own email and password) and `Staff` stay |

Storage: one table `identity.StaffRoles`: `Id` (the paired `AspNetRoles` id), `Key` (unique, the `AspNetRoles.Name` and role claim), `Title`, `TitleKey` (upper-cased title, unique index: R-3), `Description`, `IsLocked`, `Permissions` (`text[]`, the closed set of R-2; one row is read whole, so no child table), audit columns and the `xmin` row version. A new role gets the key `role-<32 hex>`, so renaming never touches claims. No foreign key to `AspNetRoles`: the repository adds and removes both rows in one `SaveChanges`.

Checks: `PermissionAuthorizationHandler` reads the user's role claims, asks `IRolePermissionsReader` (one query for all roles in the read cache of ADR-0016, 60 s, dropped on every role save in this instance) for the union, and succeeds on the action of R-5 or a reader's `view`. A failure is 403 with the usual problem response.

## HTTP contract

| Method | Route | Access | Answer |
| --- | --- | --- | --- |
| GET | `/api/admin/roles` | `system.roles:view` (also `system.users:view`, which offers the roles in «Користувачі») | roles with id, key, title, description, locked, user count, permission codes, version |
| GET | `/api/admin/roles/catalog` | `system.roles:view` | groups, sections with their actions and titles, special actions |
| POST | `/api/admin/roles` | `system.roles:edit` | `{ title, description?, copyFromRoleId? }` → 201 with the role; title taken → 409 |
| PUT | `/api/admin/roles/{roleId}` | `system.roles:edit` | `{ title, description?, permissions[], version? }` → 200; locked → 403; stale version → 409; unknown code → 400 |
| DELETE | `/api/admin/roles/{roleId}?replacementRoleId=` | `system.roles:delete` | 204; locked → 403; users but no replacement → 400 |
| GET | `/api/auth/session/me` | signed in | adds `permissions[]` |
| GET | `/api/admin/users` | `system.users:view` | adds `roleTitle` per account |
| PUT | `/api/admin/users/{userId}/role` | `system.users:edit` | `role` is any staff role key; only an administrator may give `Admin` |

Validation (FluentValidation, Ukrainian messages): title required, up to 60; description up to 200; permissions not null, up to 200 codes each up to 80 characters; ids not empty. Catalog membership and uniqueness are domain and handler rules.

Repeats: create is guarded by the unique title (a repeat answers 409, nothing is created twice); change sets the whole permission set (a target value; a repeat changes nothing) with `xmin` against lost updates; delete of a missing role answers 404. Rate limits: cheap signed-in Admin calls, the global limit is enough (`RateLimitCoverageTests`). Each change writes an `AUDIT:` log line with the role key and the actor. Contract: [OpenAPI](../../../contracts/openapi.json).

Rollout: one migration (expand only, a new table), then the migrate job seeds the three roles before the new code starts; the old role policies are removed from `PolicyNames` in the same PR. Rollback: redeploy the previous image; it ignores the new table and checks the old fixed roles again. Roles created meanwhile keep their `AspNetRoles` row but the old image gives their users no access.

## Tasks

- TS-1 Domain and catalog: `StaffRoleTests`, `PermissionCatalogTests` (codes match `PermissionCodes`, every section has `view`) — Red → Green.
- TS-2 Persistence, migration and the seeded defaults of R-8; `PermissionCatalogTests` checks the defaults, `RolesApiTests` the seeded rows.
- TS-3 Authorization handler and endpoint extensions; `PermissionCheckTests`, `PermissionActionTests` (R-5, R-6).
- TS-4 Every endpoint group on its section; `PermissionCoverageTests` (architecture: every `/api/admin` endpoint and `/api/work`, `/api/mobile` has a permission or a named policy) and the existing access tests updated.
- TS-5 Role API and users changes; `RolesApiTests` (R-2, R-3, R-4, R-9, R-10), `RoleDeletionApiTests` (R-4, R-7).
- TS-6 Maps, feature card, roles-and-policies document, ADR-0020, C4; final `backend-code-audit`.

## Tests

- Unit: `StaffRoleTests`, `RoleTitleTests`, `PermissionCatalogTests`, `PermissionCheckTests`, `PermissionActionTests`, `RoleCommandValidatorsTests`.
- Integration: `RolesApiTests`, `RoleDeletionApiTests` (PostgreSQL); the in-memory API tests sign in with built-in roles that hold their default rights (`DefaultRolePermissionsReader`), so their access checks guard R-8.
- Architecture: `PermissionCoverageTests`.

## Final audit (backend-code-audit, 2026-12-16)

Step 0: [quality targets](../../../architecture/overview/quality-targets.md) — reads P95 1 s (measured 328 ms), writes P95 2 s (1 159 ms). The check adds an in-memory lookup per staff request and one small query per instance per minute; no new hot path, no change to the targets.

| ID | Severity | Finding | Status |
| --- | --- | --- | --- |
| AF-1 | High | `DeleteRole` ignored the save outcome: a concurrent change answered 204 without deleting | fixed: 409 with the row-version message, `Produces 409` in the contract |
| AF-2 | High | the repository removed the sign-in role through a stub row without its concurrency stamp, so the delete would always fail as stale | fixed: `RemoveAsync` loads the row |
| AF-3 | Medium | every `DbUpdateException` on save was read as «title taken» | fixed: only a unique violation (`UniqueViolation.Is`) |
| AF-4 | Low | role lists sorted with the server culture | fixed: ordinal, ignoring case |
| AF-5 | Low | a user given the role between the count and the delete loses it by the `AspNetUserRoles` cascade instead of moving | accepted: one administrator edits roles; the user list shows it at once |

Checked without findings: folder axiom (architecture tests 84/84), module boundaries (other modules see only `Identity.Contracts` codes and `BuildingBlocks.Api`), DDD (root `StaffRole`, typed id, value objects as `readonly record struct` with `Create` returning a result), one `SaveChanges` per command, row version on change and delete, unique indexes on key and title, migration expand-only, validators in Ukrainian, rate limit (global soft limit: cheap signed-in admin calls), action journal (`AdminRoles` changes go to the Work activity log and `AUDIT:` lines), no new personal data, no paid service.

### Follow-up for the admin page (backend-code-audit, 2026-12-16)

`roleTitle` in `session/me` and `/api/profile` (R-10), and the staff list `GET /api/admin/users` readable by `system.work-report` (the work report lists the staff and gives them tasks). Step 0: `session/me` gains one indexed read of the few `identity.StaffRoles` rows per call through `StaffRoleDirectory` (the same read `/api/profile` already made); no change to the targets. No new findings: the contract is additive (old clients ignore the new fields), the extra reader covers only the list `GET`, and `RolesApiTests` checks both (`ANewRole_GivesItsUsersExactlyTheTickedRights`, `TheWorkReport_ReadsTheStaffList_ButNotTheUsersPage`).
