# Authorization

## Default rule

`Host.Api` configures a fallback authorization policy that requires an authenticated user. Therefore, an endpoint is protected unless it explicitly declares `[AllowAnonymous]`. Anonymous access must be explicitly described in the API contract and verified as part of the feature.

Authentication answers **who is calling**; authorization answers **whether that caller may perform the operation**.

## Endpoint access

Checked 2026-12-25, after [role permissions](../../../specs/identity/003-role-permissions/README.md) ([ADR-0020](../../decisions/0020-permissions-per-section-from-the-database.md)). Every staff area is checked by a **permission** the administrator edits in the admin «Система → Ролі та доступ», never by a fixed role.

A permission is `<section>:<action>` or a special action `extra.<name>`. The action comes from the HTTP method: `GET`/`HEAD` view, `DELETE` delete, every other method edit; a `DELETE` that only undoes an edit says so with `.WithPermissionAction("edit")`. A read also passes with the view of a **reader** section, a page that shows that data (for example «Моделі» reads products). A permission on a group and one on an endpoint must both pass.

| Endpoints | Routes | Access |
| --- | --- | --- |
| Overview («Огляд») | `/api/admin/catalog/overview`, `/api/admin/content/overview`, `GET /api/admin/order-workspace/overview` | `overview` |
| Sales: order workspace, history, site orders, customers | `/api/admin/order-workspace`, `/api/admin/orders`, `/api/admin/quick-orders`, `/api/admin/customers` | `sales.orders`, `sales.history`, `sales.site-orders`, `sales.customers` |
| Catalog: products and groups | `/api/admin/products`, `/api/admin/product-groups` | `catalog.products` (readers «Моделі», «Категорії»); «show on site» and `deleted=true` also need `extra.site-structure`, slugs `extra.seo` |
| Catalog: site models, attributes, product attributes | `/api/admin/site-models`, `/api/admin/catalog-attributes`, product attribute routes | `catalog.showcase`; attribute and filter changes also need `extra.site-structure`; a changed SEO title or description of a model needs `extra.seo` |
| Catalog: categories | `/api/categories` | `catalog.categories` (readers «Товари», «Моделі»); site names, visibility, placement and `deleted=true` need `extra.site-structure`; slug, content and search settings need `extra.seo` |
| Catalog: price types | `/api/admin/price-types` | `catalog.price-types` |
| Catalog: warehouses | `/api/admin/warehouses` | `catalog.warehouses` |
| Catalog: stock by warehouse | `/api/admin/warehouse-stocks` | `catalog.products` (readers «Замовлення», «Склади») |
| Catalog: every price of a product | `GET /api/admin/products/{id}/prices` | as the products; the purchase price also needs `extra.purchase-prices` |
| Catalog: retail price file | `/api/admin/retail-prices` | `catalog.products`; import and unlock also `extra.retail-prices` |
| Media library | `/api/admin/media/folders`, `/api/admin/media/files` | `catalog.media` (readers: the pages that pick pictures) |
| Site content | `/api/admin/content/home`, `…/wholesale`, `/api/admin/articles`, `…/contacts`, `…/documents`, `…/gallery`, `…/page-seo`, `…/seo-settings`, `…/redirects` | `site.home`, `site.wholesale`, `site.articles`, `site.contacts`, `site.documents`, `site.gallery`, `site.page-seo`, `site.seo-settings`, `site.redirects`; edits of the last three belong to «SEO-адмін» only; a changed address or SEO text of an article needs `extra.seo` |
| SEO review | `/api/admin/catalog/seo-review`, `/api/admin/content/seo-review` | `site.seo-review` |
| Site refresh | `POST /api/admin/content/site-refresh` | the edit of any site section |
| Own tasks | `/api/work` | `work.tasks` |
| Reports | `/api/admin/reports/**` | `reports.sales` |
| Requisites | `/api/admin/content/requisites` | `system.requisites` |
| Staff accounts | `/api/admin/users` | `system.users`; the list `GET` also `system.work-report` |
| 1C employees | `/api/admin/one-c-employees` | `system.one-c-employees` |
| Roles and permissions | `/api/admin/roles` | `system.roles` (reader «Користувачі», which offers the roles) |
| Work report and tasks for others | `/api/admin/work` | `system.work-report` |
| Background tasks | `/api/admin/scheduling/tasks` | `system.background-tasks` |
| Mobile manager app sync | `/api/mobile/sync/**` | `extra.mobile-app` |
| Own profile | `/api/profile` | policy `Staff` (any staff role); `email` and `password` need `RequireAdminRole` |
| Scheduler tick | `POST /internal/scheduler/tick` | anonymous for the auth middleware; only Cloud Scheduler's Google OIDC token (`Scheduler:Audience`, `Scheduler:SchedulerServiceAccount`) passes, otherwise `401`; `404` until configured |
| Sales endpoints, tag `Catalog` | `/api/sales/{lang}/catalog` | any signed-in user |
| Public catalog, articles, contacts, requisites, documents, gallery, home | `/api/catalog/{lang}`, `/api/content/**` | public |
| Quick order | `POST /api/orders` | public, rate-limited |
| Identity endpoints, tags `CookieAuth`, `MobileAuth`, `AuthSession` | login, refresh | public, rate-limited; logout and `me` need a session; `me` lists the caller's `permissions` |

`PermissionCoverageTests` (architecture tests) fails when a group under `api/admin`, `api/work` or `api/mobile` names no permission, or when a module checks the Seo or Manager role by name. A public endpoint needs `.AllowAnonymous()` and a reason in its contract.

## Roles

Staff roles are rows of `identity."StaffRoles"` (title, description, permission codes), each paired by id with an ASP.NET Identity role whose name is the role's key. The administrator creates, edits and deletes them; deleting a role with users moves them to a replacement role. Role constants for the built-in roles stay in `Identity.Contracts/Authorization/RoleNames.cs`.

| Role | Key | Rights | Created by `Host.Jobs --job=migrate` |
| --- | --- | --- | --- |
| «Адміністратор» | `Admin` | every permission except the SEO changes ([identity/004](../../../specs/identity/004-seo-administrator/README.md)); locked: never edited or deleted | yes |
| «SEO-адмін» | `SeoAdmin` | every permission; the only role that changes SEO; locked | yes |
| «SEO-спеціаліст» | `Seo` | the manager's rights and `extra.site-structure` (seeded once, editable) | yes |
| «Менеджер» | `Manager` | every section outside «Звіти» and «Система» without media delete, `extra.mobile-app`, `extra.retail-prices` (seeded once, editable) | yes |
| new roles | `role-<guid>` | what the administrator ticks | no |
| `User` | `User` | site customer, not staff | yes |

`RoleSeeder` creates missing rows only, so an edited role keeps its rights. The permission catalog (sections, groups, actions) is code: `Identity.Domain/Roles/Catalog/PermissionCatalog.cs`, with the codes other modules use in `Identity.Contracts/Authorization/PermissionCodes.cs`.

## How the check works

`RequirePermission(section, readers…)`, `RequireAnyPermission(codes…)` and `WithPermissionAction(action)` live in `BuildingBlocks.Api/Authorization`. The Identity module's `PermissionAuthorizationHandler` reads the user's role claims, asks `IRolePermissionsReader` for their codes (one query for every role, kept 60 seconds per instance in the read cache, dropped on a role save in that instance) and applies `PermissionCheck`. A handler that needs a permission for part of a request calls `http.HasAnyPermissionAsync(code)`.

Policies in `Identity.Contracts/Authorization/PolicyNames.cs`, registered by `Host.Api` in `AuthorizationPoliciesRegistrationExtensions`:

| Policy | Meaning |
| --- | --- |
| fallback | signed in |
| `RequireAdminRole` | the administrator roles, «Адміністратор» and «SEO-адмін» (own email and password of the admin account) |
| `Staff` | any staff role, whatever its rights |

## Protecting endpoints

Put the section on the group and let the method choose the action:

```csharp
var group = endpoints.MapGroup("api/admin/price-types")
    .WithTags("AdminPriceTypes")
    .RequirePermission(PermissionCodes.Sections.CatalogPriceTypes);
```

A new admin page is a new section: add it to `PermissionCatalog` (code, menu group, title, actions), to `PermissionCodes`, and decide whether the built-in roles get it in `StaffRoleDefaults` (a new section reaches existing roles only through the administrator). Do not check a role name inside a handler.

## Current-user and permission infrastructure

BuildingBlocks Infrastructure provides request-user and permission abstractions, including `HttpContextCurrentUserService` and `ClaimPermissionService`. If a use case needs current-user data, use the existing Application abstraction. Do not inject `HttpContext`, `UserManager<AppUser>`, or `RoleManager<AppRole>` into Domain or another module's Application.

## Adding a section or a special action

1. Add it to `PermissionCatalog` and `PermissionCodes`; `PermissionCatalogTests` checks they match.
2. Protect the endpoints with it and update the API contract.
3. Existing roles do not get it: the administrator ticks it in «Ролі та доступ». Say so in the feature's SDD.
