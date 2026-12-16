# Authorization

## Default rule

`Host.Api` configures a fallback authorization policy that requires an authenticated user. Therefore, an endpoint is protected unless it explicitly declares `[AllowAnonymous]`. Anonymous access must be explicitly described in the API contract and verified as part of the feature.

Authentication answers **who is calling**; authorization answers **whether that caller may perform the operation**.

## Endpoint access

Checked 2026-10-28, after the [authentication rollout](../../../specs/identity/001-authentication-rollout/README.md); the Seo role added 2026-11-06.

| Endpoints | Routes | Access |
| --- | --- | --- |
| Sales endpoints, tags `AdminOrderWorkspace`, `AdminOrders`, `AdminCustomers` | `/api/admin/order-workspace`, `/api/admin/orders`, `/api/admin/customers` | `CanManageOrders` on each group |
| Catalog endpoints, tag `AdminProducts` | `/api/admin/products` | `CanManageProducts`; slug and `deleted=true` need `CanManageSiteCatalog` |
| Catalog endpoints, tag `AdminCategories` | `/api/categories` | `CanManageProducts`; slug, content, «show on site», and `deleted=true` need `CanManageSiteCatalog` |
| Catalog endpoints, tag `AdminCatalogAttributes` | `/api/admin/catalog-attributes` | `CanManageProducts`; every change needs `CanManageSiteCatalog` |
| Catalog endpoints, tag `AdminPriceTypes` | `/api/admin/price-types` | `CanManageProducts` (list and currency change, spec sales/010) |
| Catalog endpoints, tag `AdminProductGroups` | `/api/admin/product-groups` | `CanManageProducts`; group slug needs `CanManageSiteCatalog` |
| Content endpoints, tag `AdminArticles` | `/api/admin/articles` | `CanManageContent` |
| Content endpoints, tag `CompanyContacts` | `/api/content/contacts` | public (site contacts) |
| Content endpoints, tag `AdminCompanyContacts` | `/api/admin/content/contacts` | `CanManageContent` |
| Content endpoints, tag `CompanyRequisites` | `/api/content/requisites` | public (requisites page) |
| Content endpoints, tag `AdminCompanyRequisites` | `/api/admin/content/requisites` | `RequireAdminRole` |
| Content endpoints, tag `LegalDocuments` | `/api/content/{lang}/documents/{kind}` | public (offer, privacy, returns, delivery pages) |
| Content endpoints, tag `AdminLegalDocuments` | `/api/admin/content/documents` | `CanManageContent` |
| Media endpoints, tags `AdminMediaFolders`, `AdminMediaFiles` | `/api/admin/media/folders`, `/api/admin/media/files` | `CanManageMedia`; delete needs `RequireAdminRole` |
| Identity endpoints, tag `AdminUsers` | `/api/admin/users` | `CanManageUsers`; name, email, password and avatar edits only for Manager and Seo targets (403 for Admin) |
| Work endpoints, tag `WorkTasks` | `/api/work` | `RequireManagerRole` on the group; only the caller's own tasks and report |
| Work endpoints, tag `AdminWork` | `/api/admin/work` | `RequireAdminRole` on the group |
| Scheduling endpoints, tag `AdminScheduledTasks` | `/api/admin/scheduling/tasks` | `RequireAdminRole` on the group |
| Scheduler tick | `POST /internal/scheduler/tick` | anonymous for the auth middleware; only Cloud Scheduler's Google OIDC token (`Scheduler:Audience`, `Scheduler:SchedulerServiceAccount`) passes, otherwise `401`; `404` until configured |
| Sales report upload by key | `POST /api/reports/sales/months`, `GET /api/reports/sales/uploads/{id}` (status, R-13) | anonymous for the auth middleware; only the active upload key in `X-Reports-Key` passes (SHA-256 hash lookup, made and revoked by an administrator in Reports, spec reports/001 R-12), otherwise `401`; rate limit `Upload` for the upload, `PublicRead` for the status |
| Identity endpoints, tag `Profile` | `/api/profile` | `RequireManagerRole`; `email` and `password` need `RequireAdminRole` |
| Sales endpoints, tag `Catalog` | `/api/sales/{lang}/catalog` | any signed-in user |
| Catalog endpoints, tags `Categories`, `Products` | `/api/catalog/{lang}` | public |
| Content endpoints, tag `Articles` | `/api/content/{lang}/articles`, `/api/content/articles/{id}/cover` | public (site articles) |
| Sales endpoints, tag `Order` | `POST /api/orders` (quick order) | public, rate-limited |
| Identity endpoints, tags `CookieAuth`, `MobileAuth`, `AuthSession` | login, refresh | public, rate-limited; logout and `me` need a session |

A new endpoint in an admin controller or endpoint group inherits its policy (`RequireAuthorization` on the `MapGroup`). A public endpoint needs `[AllowAnonymous]` (`.AllowAnonymous()` on an endpoint) and a reason in its contract.

## Roles

Role constants are defined in `Identity.Contracts/Authorization/RoleNames.cs` (other modules reference only `Identity.Contracts`).

| Role | Current meaning | Created by `Host.Jobs --job=migrate` |
| --- | --- | --- |
| `Admin` | System administration | yes |
| `Seo` | SEO specialist: the whole admin except «Система» (users, requisites); also edits site catalog structure | yes |
| `Manager` | Content management | yes |
| `User` | Regular authenticated user | yes |
| `Guest` | Declared role constant | no |

`RoleSeeder`, run by the separate migration job, creates only Admin, Seo, Manager, and User. Do not assign `Guest` until its provisioning and business meaning are defined.

## Access policies

Policy names are defined in `Identity.Contracts/Authorization/PolicyNames.cs`; role requirements are configured by `Host.Api` in `AuthorizationPoliciesRegistrationExtensions`.

| Policy | Allowed roles |
| --- | --- |
| `RequireAdminRole` / `CanManageUsers` | Admin |
| `CanManageSiteCatalog` | Seo, Admin |
| `RequireManagerRole` / `CanManageProducts` / `CanManageOrders` / `CanManageContent` / `CanManageMedia` | Manager, Seo, Admin |
| `CatalogRead` / `OrderCreate` | User, Manager, Seo, Admin |
| `RequireTenantAccess` | The constant exists, but the policy is not currently registered |

Do not use `RequireTenantAccess` on an endpoint until it is registered in the host and its semantics are defined.

## Protecting endpoints

Prefer an existing named policy that describes the operation:

```csharp
[HttpPut("{id:guid}")]
[Authorize(Policy = PolicyNames.CanManageProducts)]
public async Task<IActionResult> Update(Guid id, ...)
```

The controller only declares access. Commands and queries still go through `ISender`; business invariants remain in Domain/Application. Do not replace a policy with a role check inside the controller.

For a public endpoint, use `[AllowAnonymous]` and record the reason in the feature contract. This overrides the fallback authorization policy.

## Current-user and permission infrastructure

BuildingBlocks Infrastructure provides request-user and permission abstractions, including `HttpContextCurrentUserService` and `ClaimPermissionService`. If a use case needs current-user data, use the existing Application abstraction. Do not inject `HttpContext`, `UserManager<AppUser>`, or `RoleManager<AppRole>` into Domain or another module's Application.

## Adding a policy or role

1. Check whether an existing policy already describes the business operation.
2. If not, define the policy name in Identity Application and the role requirement in Host.Api authorization registration.
3. If a new role is needed, add a constant in Identity Domain and plan its creation through the separate migration job. Define which existing and future users receive it.
4. Protect the endpoint with the new rule, update the API contract, and manually verify both denied and allowed requests.

Adding a role changes authorization, not just a string: it affects initial provisioning, user assignment, documentation, and deployment order.
